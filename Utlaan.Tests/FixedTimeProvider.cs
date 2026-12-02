namespace Utlaan.Tests;

// Clock that always returns the same time, so dates are testable
public class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
