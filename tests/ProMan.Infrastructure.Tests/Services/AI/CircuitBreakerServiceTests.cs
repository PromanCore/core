using FluentAssertions;
using Microsoft.Extensions.Options;
using ProMan.Application.Common.Settings;
using ProMan.Infrastructure.Services.AI;

namespace ProMan.Infrastructure.Tests.Services.AI;

public class CircuitBreakerServiceTests
{
    private const string PrimaryModelKey = "gemini:gemini-3.1-flash-lite-preview";
    private const string SecondaryModelKey = "gemini:gemini-3-flash-preview";

    [Fact]
    public void TryBeginRequest_GivenThresholdReachedWithinWindow_ShouldOpenCircuit()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 4, 22, 12, 0, 0, TimeSpan.Zero));
        var service = CreateService(timeProvider);

        for (var attempt = 0; attempt < 5; attempt++)
        {
            service.TryBeginRequest(PrimaryModelKey).Should().BeTrue();
            service.RecordFailure(PrimaryModelKey);
            timeProvider.Advance(TimeSpan.FromMinutes(1));
        }

        service.IsAvailable(PrimaryModelKey).Should().BeFalse();
        service.TryBeginRequest(PrimaryModelKey).Should().BeFalse();
    }

    [Fact]
    public void TryBeginRequest_GivenResetWindowElapsed_ShouldAllowProbeAndRecoverOnSuccess()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 4, 22, 12, 0, 0, TimeSpan.Zero));
        var service = CreateService(timeProvider);

        for (var attempt = 0; attempt < 5; attempt++)
            service.RecordFailure(PrimaryModelKey);

        timeProvider.Advance(TimeSpan.FromMinutes(16));

        service.IsAvailable(PrimaryModelKey).Should().BeTrue();
        service.TryBeginRequest(PrimaryModelKey).Should().BeTrue();
        service.TryBeginRequest(PrimaryModelKey).Should().BeFalse();

        service.RecordSuccess(PrimaryModelKey);

        service.IsAvailable(PrimaryModelKey).Should().BeTrue();
        service.TryBeginRequest(PrimaryModelKey).Should().BeTrue();
    }

    [Fact]
    public void TryBeginRequest_GivenPrimaryModelCircuitIsOpen_ShouldNotBlockSecondaryModel()
    {
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 4, 22, 12, 0, 0, TimeSpan.Zero));
        var service = CreateService(timeProvider);

        service.Trip(PrimaryModelKey);

        service.IsAvailable(PrimaryModelKey).Should().BeFalse();
        service.TryBeginRequest(PrimaryModelKey).Should().BeFalse();
        service.IsAvailable(SecondaryModelKey).Should().BeTrue();
        service.TryBeginRequest(SecondaryModelKey).Should().BeTrue();
    }

    private static CircuitBreakerService CreateService(TimeProvider timeProvider)
    {
        return new CircuitBreakerService(Options.Create(new AISettings
        {
            CircuitBreakerThreshold = 5,
            CircuitBreakerWindowMinutes = 10,
            CircuitBreakerResetMinutes = 15
        }), timeProvider);
    }

    private sealed class FakeTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow;

        public FakeTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow()
        {
            return _utcNow;
        }

        public void Advance(TimeSpan duration)
        {
            _utcNow = _utcNow.Add(duration);
        }
    }
}
