using DocReader.Api.Models;

namespace DocReader.Api.Services;

public interface ITransactionCategorizer
{
    Task<List<Transaction>> CategorizeAsync(List<Transaction> transactions, CancellationToken cancellationToken);
}
