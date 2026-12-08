using DocReader.Api.Ai;
using DocReader.Api.Demo;
using DocReader.Tests.Fakes;

namespace DocReader.Tests.Demo;

public class AiBudgetTests
{
    [Fact]
    public void Demo_visitors_share_a_small_pool()
    {
        var budget = TestBudget.Create(maxPerHour: 40, demoPerHour: 2);

        Assert.Equal(BudgetResult.Allowed, budget.TryUse(isDemo: true));
        Assert.Equal(BudgetResult.Allowed, budget.TryUse(isDemo: true));
        Assert.Equal(BudgetResult.DemoLimitReached, budget.TryUse(isDemo: true));

        // Signed up users are not held back by the demo pool.
        Assert.Equal(BudgetResult.Allowed, budget.TryUse(isDemo: false));
    }

    [Fact]
    public void Site_cap_applies_to_everyone()
    {
        var budget = TestBudget.Create(maxPerHour: 1, demoPerHour: 10);

        budget.TryUse(isDemo: false);

        Assert.Equal(BudgetResult.SiteLimitReached, budget.TryUse(isDemo: false));
        Assert.Equal(BudgetResult.SiteLimitReached, budget.TryUse(isDemo: true));
    }

    [Fact]
    public void Reads_free_up_after_an_hour()
    {
        var time = new TestTime();
        var budget = TestBudget.Create(maxPerHour: 40, demoPerHour: 1, time: time);
        budget.TryUse(isDemo: true);

        time.Now = time.Now.AddMinutes(59);
        Assert.Equal(BudgetResult.DemoLimitReached, budget.TryUse(isDemo: true));

        time.Now = time.Now.AddMinutes(1);
        Assert.Equal(BudgetResult.Allowed, budget.TryUse(isDemo: true));
    }

    [Theory]
    [InlineData("2026-06-01T07:30:00", 0.5)]  // later today
    [InlineData("2026-06-01T08:00:00", 24)]   // just ran, so tomorrow
    [InlineData("2026-06-01T20:00:00", 12)]   // tomorrow morning
    public void Reset_runs_at_the_next_reset_hour(string now, double expectedHours)
    {
        var wait = DemoResetService.TimeUntilNextReset(DateTime.Parse(now), resetHourUtc: 8);

        Assert.Equal(TimeSpan.FromHours(expectedHours), wait);
    }

    [Theory]
    [InlineData("visitor-1234@demo.docreader.local", true)]
    [InlineData("someone@example.com", false)]
    [InlineData(null, false)]
    public void Demo_accounts_are_recognized_by_their_domain(string? email, bool expected)
    {
        Assert.Equal(expected, DemoAccounts.IsDemo(email));
    }
}
