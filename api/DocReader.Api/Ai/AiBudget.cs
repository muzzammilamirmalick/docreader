using Microsoft.Extensions.Options;

namespace DocReader.Api.Ai;

public class AiBudgetOptions
{
    // A cap for everyone together, so a flood of sign ups cannot run up the bill.
    public int MaxReadsPerHour { get; set; } = 40;

    // All demo visitors share this smaller pool.
    public int DemoReadsPerHour { get; set; } = 10;
}

// Counts model reads in the last hour. One read is one uploaded document
// (at most two model calls: extraction plus categories).
// Kept in memory, so a restart resets the count. That is fine for a single small server.
public class AiBudget(IOptions<AiBudgetOptions> options, TimeProvider time)
{
    private readonly AiBudgetOptions _options = options.Value;
    private readonly Queue<DateTimeOffset> _allReads = new();
    private readonly Queue<DateTimeOffset> _demoReads = new();
    private readonly Lock _lock = new();

    public BudgetResult TryUse(bool isDemo)
    {
        lock (_lock)
        {
            var now = time.GetUtcNow();
            DropOlderThanAnHour(_allReads, now);
            DropOlderThanAnHour(_demoReads, now);

            if (_allReads.Count >= _options.MaxReadsPerHour)
                return BudgetResult.SiteLimitReached;

            if (isDemo && _demoReads.Count >= _options.DemoReadsPerHour)
                return BudgetResult.DemoLimitReached;

            _allReads.Enqueue(now);
            if (isDemo)
                _demoReads.Enqueue(now);

            return BudgetResult.Allowed;
        }
    }

    private static void DropOlderThanAnHour(Queue<DateTimeOffset> reads, DateTimeOffset now)
    {
        while (reads.Count > 0 && now - reads.Peek() >= TimeSpan.FromHours(1))
            reads.Dequeue();
    }
}

public enum BudgetResult
{
    Allowed,
    DemoLimitReached,
    SiteLimitReached
}
