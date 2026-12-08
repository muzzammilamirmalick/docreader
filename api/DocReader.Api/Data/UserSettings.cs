namespace DocReader.Api.Data;

public class UserSettings
{
    public string UserId { get; set; } = "";
    public decimal TransactionLimit { get; set; } = DefaultTransactionLimit;

    public const decimal DefaultTransactionLimit = 5000m;
}
