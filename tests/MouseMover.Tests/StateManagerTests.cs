using MouseMover.State;
using Xunit;

namespace MouseMover.Tests;

public class StateManagerTests
{
    [Fact]
    public void InitialState_IsStopped()
    {
        var manager = new StateManager();
        Assert.Equal(AppState.Stopped, manager.CurrentState);
    }

    [Fact]
    public void TryTransitionTo_FiresEventOnlyWhenStateChanges()
    {
        var manager = new StateManager();
        var observed = new List<AppState>();
        manager.StateChanged += (_, s) => observed.Add(s);

        Assert.False(manager.TryTransitionTo(AppState.Stopped));
        Assert.True(manager.TryTransitionTo(AppState.Running));
        Assert.False(manager.TryTransitionTo(AppState.Running));
        Assert.True(manager.TryTransitionTo(AppState.Paused));
        Assert.True(manager.TryTransitionTo(AppState.Stopped));

        Assert.Equal(new[] { AppState.Running, AppState.Paused, AppState.Stopped }, observed);
    }
}
