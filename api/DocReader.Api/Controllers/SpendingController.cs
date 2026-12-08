using System.Security.Claims;
using DocReader.Api.Dtos;
using DocReader.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocReader.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/spending")]
public class SpendingController(DocumentService documents) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // Leave documentId out to see spending across all statements.
    [HttpGet]
    public Task<List<SpendingItem>> Get([FromQuery] int? documentId, CancellationToken cancellationToken) =>
        documents.GetSpendingAsync(UserId, documentId, cancellationToken);
}
