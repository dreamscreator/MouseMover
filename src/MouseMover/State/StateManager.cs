namespace MouseMover.State;

/// <summary>
/// Thread-safe manager for the application's operational state.
/// </summary>
public sealed class StateManager
{
    private readonly object _sync = new();
    private AppState _currentState = AppState.Stopped;

    public event EventHandler<AppState>? StateChanged;

    public AppState CurrentState
    {
        get
        {
            lock (_sync)
            {
                return _currentState;
            }
        }
    }

    public bool TryTransitionTo(AppState nextState)
    {
        bool changed;
        lock (_sync)
        {
            if (_currentState == nextState)
            {
                return false;
            }

            _currentState = nextState;
            changed = true;
        }

        if (changed)
        {
            StateChanged?.Invoke(this, nextState);
        }

        return true;
    }

    public void SetState(AppState nextState)
    {
        TryTransitionTo(nextState);
    }
}
