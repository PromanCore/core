using ProMan.Application.Common.Settings;
using Microsoft.Extensions.Options;

namespace ProMan.Infrastructure.Services.AI;

public class CircuitBreakerService
{
    private const string DefaultCircuitKey = "default";

    private readonly object _syncLock = new();
    private readonly AISettings _settings;
    private readonly TimeProvider _timeProvider;
    private readonly Dictionary<string, CircuitState> _circuits = new(StringComparer.OrdinalIgnoreCase);

    public CircuitBreakerService(IOptions<AISettings> settings, TimeProvider? timeProvider = null)
    {
        _settings = settings.Value;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public bool IsAvailable()
    {
        return IsAvailable(DefaultCircuitKey);
    }

    public bool IsAvailable(string circuitKey)
    {
        lock (_syncLock)
        {
            var state = GetState(circuitKey);

            if (state.OpenedAt is null)
                return true;

            if (!HasResetWindowElapsed(state))
                return false;

            return !state.ProbeInProgress;
        }
    }

    public bool TryBeginRequest()
    {
        return TryBeginRequest(DefaultCircuitKey);
    }

    public bool TryBeginRequest(string circuitKey)
    {
        lock (_syncLock)
        {
            var state = GetState(circuitKey);

            if (state.OpenedAt is null)
                return true;

            if (!HasResetWindowElapsed(state))
                return false;

            if (state.ProbeInProgress)
                return false;

            state.ProbeInProgress = true;
            return true;
        }
    }

    public void RecordSuccess()
    {
        RecordSuccess(DefaultCircuitKey);
    }

    public void RecordSuccess(string circuitKey)
    {
        lock (_syncLock)
        {
            var state = GetState(circuitKey);
            state.FailureTimestamps.Clear();
            state.OpenedAt = null;
            state.ProbeInProgress = false;
        }
    }

    public void ReleaseProbe()
    {
        ReleaseProbe(DefaultCircuitKey);
    }

    public void ReleaseProbe(string circuitKey)
    {
        lock (_syncLock)
        {
            GetState(circuitKey).ProbeInProgress = false;
        }
    }

    public void RecordFailure()
    {
        RecordFailure(DefaultCircuitKey);
    }

    public void RecordFailure(string circuitKey)
    {
        lock (_syncLock)
        {
            var now = GetUtcNow();
            var state = GetState(circuitKey);
            state.ProbeInProgress = false;

            PruneFailures(state, now);
            state.FailureTimestamps.Add(now);

            if (state.FailureTimestamps.Count >= _settings.CircuitBreakerThreshold)
            {
                state.OpenedAt = now;
            }
        }
    }

    public void Trip(string circuitKey)
    {
        lock (_syncLock)
        {
            var state = GetState(circuitKey);
            state.ProbeInProgress = false;
            state.OpenedAt = GetUtcNow();
        }
    }

    private bool HasResetWindowElapsed(CircuitState state)
    {
        if (state.OpenedAt is null)
            return true;

        return GetUtcNow() - state.OpenedAt.Value >= TimeSpan.FromMinutes(_settings.CircuitBreakerResetMinutes);
    }

    private void PruneFailures(CircuitState state, DateTimeOffset now)
    {
        var window = TimeSpan.FromMinutes(_settings.CircuitBreakerWindowMinutes);
        state.FailureTimestamps.RemoveAll(timestamp => now - timestamp > window);
    }

    private CircuitState GetState(string circuitKey)
    {
        if (_circuits.TryGetValue(circuitKey, out var state))
            return state;

        state = new CircuitState();
        _circuits[circuitKey] = state;
        return state;
    }

    private DateTimeOffset GetUtcNow()
    {
        return _timeProvider.GetUtcNow();
    }

    private sealed class CircuitState
    {
        public List<DateTimeOffset> FailureTimestamps { get; } = [];
        public DateTimeOffset? OpenedAt { get; set; }
        public bool ProbeInProgress { get; set; }
    }
}
