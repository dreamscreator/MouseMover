using System.Drawing;
using MouseMover.Engine;
using MouseMover.Monitors;
using MouseMover.State;
using Xunit;

namespace MouseMover.Tests;

public class CursorMoverEngineTests
{
    private sealed class FakeMonitorProvider : IMonitorProvider
    {
        public IReadOnlyList<Rectangle> GetMonitorBounds() => new[] { new Rectangle(0, 0, 1920, 1080) };
    }

    private sealed class FakeCursorController : ICursorController
    {
        private readonly object _sync = new();
        public Point Position { get; set; } = new(100, 100);
        public bool ButtonPressed { get; set; }
        public bool ThrowOnSet { get; set; }
        public List<Point> RecordedPositions { get; } = new();

        public bool TryGetPosition(out Point position)
        {
            lock (_sync)
            {
                position = Position;
                return true;
            }
        }

        public bool SetPosition(int x, int y)
        {
            if (ThrowOnSet)
            {
                throw new InvalidOperationException("Simulated SetCursorPos failure");
            }

            lock (_sync)
            {
                Position = new Point(x, y);
                RecordedPositions.Add(Position);
                return true;
            }
        }

        public bool IsAnyMouseButtonPressed() => ButtonPressed;
    }

    [Fact]
    public async Task Start_MovesCursorSmoothly_AndPreventsDuplicateTasks()
    {
        var state = new StateManager();
        var selector = new TargetSelector(new FakeMonitorProvider(), new Random(123));
        var cursor = new FakeCursorController();
        using var engine = new CursorMoverEngine(state, selector, cursor, new Random(123));

        Assert.True(engine.Start());
        Assert.False(engine.Start()); // Duplicate start must be ignored
        Assert.Equal(AppState.Running, state.CurrentState);

        await Task.Delay(350);
        engine.Stop();

        Assert.Equal(AppState.Stopped, state.CurrentState);
        Assert.True(cursor.RecordedPositions.Count >= 5, "Expected multiple smooth intermediate cursor updates.");
    }

    [Fact]
    public async Task MouseButtonPressed_SuspendsMovementToPaused()
    {
        var state = new StateManager();
        var selector = new TargetSelector(new FakeMonitorProvider(), new Random(7));
        var cursor = new FakeCursorController { ButtonPressed = true };
        using var engine = new CursorMoverEngine(state, selector, cursor, new Random(7));

        engine.Start();
        await Task.Delay(150);

        Assert.Equal(AppState.Paused, state.CurrentState);
        Assert.Empty(cursor.RecordedPositions);

        engine.Stop();
        Assert.Equal(AppState.Stopped, state.CurrentState);
    }

    [Fact]
    public async Task ManualCursorMovement_SuspendsMovementToPaused()
    {
        var state = new StateManager();
        var selector = new TargetSelector(new FakeMonitorProvider(), new Random(99));
        var cursor = new FakeCursorController();
        using var engine = new CursorMoverEngine(state, selector, cursor, new Random(99));

        engine.Start();
        await Task.Delay(120);

        // Simulate user physically moving the mouse far from expected position
        cursor.Position = new Point(1500, 900);
        await Task.Delay(150);

        Assert.Equal(AppState.Paused, state.CurrentState);

        engine.Stop();
        Assert.Equal(AppState.Stopped, state.CurrentState);
    }

    [Fact]
    public async Task EngineException_StopsMovementAndRaisesEngineError()
    {
        var state = new StateManager();
        var selector = new TargetSelector(new FakeMonitorProvider(), new Random(1));
        var cursor = new FakeCursorController { ThrowOnSet = true };
        using var engine = new CursorMoverEngine(state, selector, cursor, new Random(1));

        Exception? captured = null;
        var tcs = new TaskCompletionSource<bool>();
        engine.EngineError += (_, ex) =>
        {
            captured = ex;
            tcs.TrySetResult(true);
        };

        engine.Start();
        await Task.WhenAny(tcs.Task, Task.Delay(2000));

        Assert.NotNull(captured);
        Assert.Equal(AppState.Stopped, state.CurrentState);
    }
}
