using DocReader.Api.Checks;
using DocReader.Api.Models;
using static DocReader.Tests.Checks.TestDocuments;

namespace DocReader.Tests.Checks;

public class BalanceCheckTests
{
    private readonly BalanceCheck _check = new();
    private readonly CheckContext _context = new();

    [Fact]
    public void No_flag_when_balances_line_up()
    {
        var doc = Statement(opening: 1000m, closing: 1150m, 500m, -300m, -50m);

        Assert.Empty(_check.Run(doc, _context));
    }

    [Fact]
    public void Flags_when_closing_balance_is_off()
    {
        var doc = Statement(opening: 1000m, closing: 1200m, 500m, -300m, -50m);

        var flag = Assert.Single(_check.Run(doc, _context));

        Assert.Equal(Severity.Error, flag.Severity);
        Assert.Equal(1150m, flag.Expected);
        Assert.Equal(1200m, flag.Found);
        Assert.Equal(50m, flag.Difference);
    }

    [Fact]
    public void No_flag_for_a_quiet_month_with_no_transactions()
    {
        Assert.Empty(_check.Run(Statement(opening: 250m, closing: 250m), _context));
    }

    [Fact]
    public void Ignores_invoices()
    {
        Assert.Empty(_check.Run(Invoice(), _context));
    }
}

public class LargeTransactionCheckTests
{
    private readonly LargeTransactionCheck _check = new();

    [Fact]
    public void Flags_a_deposit_over_the_limit()
    {
        var doc = Statement(opening: 0m, closing: 7000m, 7000m);
        var context = new CheckContext { TransactionLimit = 5000m };

        var flag = Assert.Single(_check.Run(doc, context));

        Assert.Equal(Severity.Warning, flag.Severity);
        Assert.Equal(5000m, flag.Expected);
        Assert.Equal(7000m, flag.Found);
        Assert.Equal(2000m, flag.Difference);
    }

    [Fact]
    public void Flags_a_withdrawal_over_the_limit()
    {
        var doc = Statement(opening: 9000m, closing: 2500m, -6500m);
        var context = new CheckContext { TransactionLimit = 5000m };

        var flag = Assert.Single(_check.Run(doc, context));

        Assert.Equal(6500m, flag.Found);
    }

    [Fact]
    public void Amount_equal_to_the_limit_is_fine()
    {
        var doc = Statement(opening: 0m, closing: 5000m, 5000m);

        Assert.Empty(_check.Run(doc, new CheckContext { TransactionLimit = 5000m }));
    }

    [Fact]
    public void Uses_the_limit_the_user_set()
    {
        var doc = Statement(opening: 0m, closing: 150m, 100m, 50m);

        var flags = _check.Run(doc, new CheckContext { TransactionLimit = 75m }).ToList();

        Assert.Single(flags);
        Assert.Contains("Transaction 1", flags[0].Message);
    }

    [Fact]
    public void Flags_each_large_transaction_separately()
    {
        var doc = Statement(opening: 0m, closing: 0m, 6000m, -6000m, 20m);

        Assert.Equal(2, _check.Run(doc, new CheckContext()).Count());
    }

    [Fact]
    public void Flags_an_invoice_total_over_the_limit()
    {
        var doc = Invoice(subtotal: 10000m, tax: 1300m, total: 11300m);

        var flag = Assert.Single(_check.Run(doc, new CheckContext { TransactionLimit = 5000m }));

        Assert.Equal(6300m, flag.Difference);
    }
}

public class CheckRunnerTests
{
    private readonly CheckRunner _runner = new();

    [Fact]
    public void Clean_invoice_has_no_flags()
    {
        var doc = Invoice(subtotal: 100m, tax: 13m, total: 113m, lineAmounts: [70m, 30m]);

        Assert.Empty(_runner.Run(doc, new CheckContext()));
    }

    [Fact]
    public void Invoice_with_several_problems_gets_one_flag_per_problem()
    {
        // Lines add to 90, tax is 5% and the total is wrong.
        var doc = Invoice(subtotal: 100m, tax: 5m, total: 120m, lineAmounts: [60m, 30m]);

        var checks = _runner.Run(doc, new CheckContext()).Select(f => f.Check).ToList();

        Assert.Equal(["line-items", "hst", "total"], checks);
    }

    [Fact]
    public void Clean_statement_has_no_flags()
    {
        var doc = Statement(opening: 500m, closing: 450m, -25m, -25m);

        Assert.Empty(_runner.Run(doc, new CheckContext()));
    }
}
