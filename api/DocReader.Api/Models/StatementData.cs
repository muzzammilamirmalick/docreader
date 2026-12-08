namespace DocReader.Api.Models;

public record StatementData
{
    public string BankName { get; init; } = "";
    public DateOnly? PeriodStart { get; init; }
    public DateOnly? PeriodEnd { get; init; }
    public decimal OpeningBalance { get; init; }
    public decimal ClosingBalance { get; init; }
    public List<Transaction> Transactions { get; init; } = [];
}

// Money coming in is positive, money going out is negative.
public record Transaction
{
    public DateOnly Date { get; init; }
    public string Description { get; init; } = "";
    public decimal Amount { get; init; }
    public string? Category { get; init; }
}
