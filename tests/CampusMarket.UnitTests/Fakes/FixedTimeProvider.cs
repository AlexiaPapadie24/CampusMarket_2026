namespace CampusMarket.UnitTests.Fakes;

/// <summary>Deterministic clock: every call returns the same instant.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
