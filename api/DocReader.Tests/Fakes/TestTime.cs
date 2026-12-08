using DocReader.Api.Ai;
using Microsoft.Extensions.Options;

namespace DocReader.Tests.Fakes;

// A clock the test can move forward by hand.
public class TestTime : TimeProvider
{
    public DateTimeOffset Now { get; set; } = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => Now;
}

public static class TestBudget
{
    public static AiBudget Create(int maxPerHour = 40, int demoPerHour = 10, TimeProvider? time = null) =>
        new(Options.Create(new AiBudgetOptions { MaxReadsPerHour = maxPerHour, DemoReadsPerHour = demoPerHour }),
            time ?? new TestTime());
}
