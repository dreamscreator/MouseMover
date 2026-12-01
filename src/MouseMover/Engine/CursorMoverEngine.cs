using System.Diagnostics;
using System.Drawing;
using MouseMover.Config;
using MouseMover.Monitors;
using MouseMover.State;

namespace MouseMover.Engine;

/// <summary>
/// Asynchronous cursor movement engine with smooth interpolation,
/// manual intervention detection, and emergency stop guarantees.
/// </summary>
public sealed class CursorMoverEngine : IDisposable
{
    private readonly StateManager _stateManager;
    private readonly TargetSelector _targetSelector;
    private readonly ICursorController _cursor;
    private readonly Random _random;
    private readonly object _lifecycleLock = new();

    private CancellationTokenSource? _cts;
    private Task? _workerTask;
    private bool _disposed;

    public event EventHandler<Exception>? EngineError;

    public CursorMoverEngine(
        StateManager stateManager,
        TargetSelector targetSelector,
        ICursorController cursor,
        Random? random = null)
    {
        _stateManager = stateManager ?? throw new ArgumentNullException(nameof(stateManager));
        _targetSelector = targetSelector ?? throw new ArgumentNullException(nameof(targetSelector));
        _cursor = cursor ?? throw new ArgumentNullException(nameof(cursor));
        _random = random ?? Random.Shared;
    }

    public bool Start()
    {
        lock (_lifecycleLock)
        {
            if (_disposed || _cts is not null)
            {
                return false;
            }

            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;
            _stateManager.SetState(AppState.Running);
            _workerTask = Task.Run(() => RunLoopAsync(token), token);
            return true;
        }
    }

    public void Stop()
    {
        CancellationTokenSource? ctsToCancel;
        lock (_lifecycleLock)
        {
            ctsToCancel = _cts;
            _cts = null;
        }

        if (ctsToCancel is not null)
        {
            try
            {
                ctsToCancel.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
            finally
            {
                ctsToCancel.Dispose();
            }
        }

        _stateManager.SetState(AppState.Stopped);
    }

    private async Task RunLoopAsync(CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                if (_cursor.IsAnyMouseButtonPressed())
                {
                    await HandleManualInterventionAsync(token).ConfigureAwait(false);
                    continue;
                }

                if (!_cursor.TryGetPosition(out Point startPos))
                {
                    throw new InvalidOperationException("No se pudo leer la posición actual del cursor.");
                }

                Point targetPos = _targetSelector.SelectNextTarget(startPos);
                int moveDurationMs = _random.Next(MotionConfig.MinMoveDurationMs, MotionConfig.MaxMoveDurationMs + 1);

                bool interrupted = await MoveSmoothlyAsync(startPos, targetPos, moveDurationMs, token)
                    .ConfigureAwait(false);

                if (interrupted)
                {
                    await HandleManualInterventionAsync(token).ConfigureAwait(false);
                    continue;
                }

                int pauseDurationMs = _random.Next(MotionConfig.MinPauseDurationMs, MotionConfig.MaxPauseDurationMs + 1);
                bool pausedInterrupted = await WaitPauseCheckingManualAsync(targetPos, pauseDurationMs, token)
                    .ConfigureAwait(false);

                if (pausedInterrupted)
                {
                    await HandleManualInterventionAsync(token).ConfigureAwait(false);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown / stop requested.
        }
        catch (Exception ex)
        {
            EngineError?.Invoke(this, ex);
        }
        finally
        {
            lock (_lifecycleLock)
            {
                _cts?.Dispose();
                _cts = null;
                _workerTask = null;
            }

            _stateManager.SetState(AppState.Stopped);
        }
    }

    private async Task<bool> MoveSmoothlyAsync(Point start, Point target, int durationMs, CancellationToken token)
    {
        var stopwatch = Stopwatch.StartNew();
        Point expectedPos = start;

        while (!token.IsCancellationRequested)
        {
            if (_cursor.IsAnyMouseButtonPressed())
            {
                return true;
            }

            double elapsedMs = stopwatch.Elapsed.TotalMilliseconds;
            double rawProgress = durationMs > 0 ? Math.Min(1.0, elapsedMs / durationMs) : 1.0;
            double easedProgress = MotionMath.EaseInOutCubic(rawProgress);
            Point nextPos = MotionMath.Interpolate(start, target, easedProgress);

            if (!_cursor.SetPosition(nextPos.X, nextPos.Y))
            {
                throw new InvalidOperationException("No se pudo actualizar la posición del cursor.");
            }

            expectedPos = nextPos;

            if (rawProgress >= 1.0)
            {
                return false;
            }

            await Task.Delay(MotionConfig.UpdateIntervalMs, token).ConfigureAwait(false);

            if (_cursor.IsAnyMouseButtonPressed())
            {
                return true;
            }

            if (_cursor.TryGetPosition(out Point actualPos) && HasUserMovedCursor(expectedPos, actualPos))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<bool> WaitPauseCheckingManualAsync(Point expectedPos, int pauseDurationMs, CancellationToken token)
    {
        var stopwatch = Stopwatch.StartNew();

        while (stopwatch.ElapsedMilliseconds < pauseDurationMs && !token.IsCancellationRequested)
        {
            int remaining = (int)(pauseDurationMs - stopwatch.ElapsedMilliseconds);
            int slice = Math.Clamp(remaining, 1, MotionConfig.ManualCheckIntervalMs);

            await Task.Delay(slice, token).ConfigureAwait(false);

            if (_cursor.IsAnyMouseButtonPressed())
            {
                return true;
            }

            if (_cursor.TryGetPosition(out Point actualPos) && HasUserMovedCursor(expectedPos, actualPos))
            {
                return true;
            }
        }

        return false;
    }

    private async Task HandleManualInterventionAsync(CancellationToken token)
    {
        _stateManager.SetState(AppState.Paused);

        _cursor.TryGetPosition(out Point lastObservedPos);
        var idleWatch = Stopwatch.StartNew();

        while (idleWatch.ElapsedMilliseconds < MotionConfig.ManualPauseDurationMs && !token.IsCancellationRequested)
        {
            await Task.Delay(MotionConfig.ManualCheckIntervalMs, token).ConfigureAwait(false);

            bool buttonDown = _cursor.IsAnyMouseButtonPressed();
            bool moved = _cursor.TryGetPosition(out Point currentPos) && HasUserMovedCursor(lastObservedPos, currentPos);

            if (buttonDown || moved)
            {
                lastObservedPos = currentPos;
                idleWatch.Restart();
            }
        }

        if (!token.IsCancellationRequested)
        {
            _stateManager.SetState(AppState.Running);
        }
    }

    private static bool HasUserMovedCursor(Point expected, Point actual)
    {
        return Math.Abs(actual.X - expected.X) > MotionConfig.CursorDeviationTolerancePx
            || Math.Abs(actual.Y - expected.Y) > MotionConfig.CursorDeviationTolerancePx;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Stop();
    }
}
