using DocReader.Api.Models;

namespace DocReader.Api.Checks;

public interface ICheck
{
    IEnumerable<Flag> Run(DocumentData document, CheckContext context);
}
