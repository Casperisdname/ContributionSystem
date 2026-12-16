namespace ContributionSystem.Tests;

// Freezes "now" so date-based tests never break as time passes
public sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}