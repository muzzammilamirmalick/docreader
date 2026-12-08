using System.Security.Claims;
using DocReader.Api.Dtos;
using DocReader.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DocReader.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/settings")]
public class SettingsController(DocumentService documents) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<SettingsDto> Get(CancellationToken cancellationToken) =>
        new(await documents.GetTransactionLimitAsync(UserId, cancellationToken));

    [HttpPut]
    public async Task<ActionResult<SettingsDto>> Update(SettingsDto settings, CancellationToken cancellationToken)
    {
        if (settings.TransactionLimit <= 0)
            return Problem("The limit must be greater than zero.", statusCode: 400);

        await documents.SetTransactionLimitAsync(UserId, settings.TransactionLimit, cancellationToken);
        return settings;
    }
}
