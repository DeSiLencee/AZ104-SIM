using AzureScope.Simulation.Identity;
using AzureScope.Web.Identity;
using Xunit;

namespace AzureScope.Tests;

public sealed class SessionExpirationTests
{
    private sealed class Clock : TimeProvider
    {
        internal DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public void ProductionIdleAndAbsoluteLimitsUseInjectedClock()
    {
        var clock = new Clock();
        using var store = new IdentitySessionStore(clock, IdentityLifetime.Default);
        var selected = store.Write("a", IdentityMode.Preview, Guid.NewGuid());
        store.Write("b", IdentityMode.TrainingOperator, null);
        clock.Now += TimeSpan.FromMinutes(55);
        Assert.Equal(selected.Generation, store.Read("a")!.Generation);
        clock.Now += TimeSpan.FromMinutes(5);
        Assert.Null(store.Read("b"));
        Assert.Equal(selected.UserId, store.Read("a")!.UserId);
        for (var i = 0; i < 11; i++)
        {
            clock.Now += TimeSpan.FromMinutes(55);
            Assert.NotNull(store.Read("a"));
        }
        clock.Now += TimeSpan.FromMinutes(55);
        Assert.Null(store.Read("a"));
        var recovered = store.Write("a", IdentityMode.TrainingOperator, null);
        Assert.NotEqual(selected.Generation, recovered.Generation);
    }
}
