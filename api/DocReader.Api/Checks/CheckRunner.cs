using DocReader.Api.Models;

namespace DocReader.Api.Checks;

// Runs every check and collects the flags. Plain rules, no AI, so each result can be explained.
public class CheckRunner
{
    private readonly List<ICheck> _checks =
    [
        new LineItemsCheck(),
        new HstCheck(),
        new TotalCheck(),
        new BalanceCheck(),
        new DuplicateInvoiceCheck(),
        new LargeTransactionCheck()
    ];

    public List<Flag> Run(DocumentData document, CheckContext context) =>
        _checks.SelectMany(check => check.Run(document, context)).ToList();
}
