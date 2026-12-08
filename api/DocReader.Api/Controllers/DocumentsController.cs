using System.Security.Claims;
using System.Text;
using DocReader.Api.Demo;
using DocReader.Api.Dtos;
using DocReader.Api.Files;
using DocReader.Api.Models;
using DocReader.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DocReader.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/documents")]
public class DocumentsController(DocumentService documents) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpPost]
    [EnableRateLimiting(RateLimits.Upload)]
    [RequestSizeLimit(FileTypeDetector.MaxFileSize + 64 * 1024)]
    public async Task<ActionResult<DocumentDetail>> Upload(
        IFormFile? file, [FromForm] bool keepFile, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return Problem("Please choose a file to upload.", statusCode: 400);

        if (file.Length > FileTypeDetector.MaxFileSize)
            return Problem("The file is larger than 10 MB.", statusCode: 400);

        byte[] bytes;
        using (var stream = new MemoryStream())
        {
            await file.CopyToAsync(stream, cancellationToken);
            bytes = stream.ToArray();
        }

        FileKind kind = FileTypeDetector.Detect(bytes);
        if (kind == FileKind.Unknown)
            return Problem("Only PDF, PNG and JPG files are supported.", statusCode: 400);

        try
        {
            bool isDemo = DemoAccounts.IsDemo(User.Identity?.Name);
            var detail = await documents.CreateAsync(UserId, isDemo, file.FileName, bytes, kind, keepFile, cancellationToken);
            return CreatedAtAction(nameof(Get), new { id = detail.Id }, detail);
        }
        catch (AiLimitException ex)
        {
            return Problem(ex.Message, statusCode: 429);
        }
        catch (ExtractionException ex)
        {
            return Problem(ex.Message, statusCode: 422);
        }
    }

    [HttpGet]
    public async Task<List<DocumentSummary>> List(
        [FromQuery] string? search, [FromQuery] DocumentType? type, [FromQuery] bool flaggedOnly,
        CancellationToken cancellationToken)
    {
        return await documents.ListAsync(UserId, search, type, flaggedOnly, cancellationToken);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DocumentDetail>> Get(int id, CancellationToken cancellationToken)
    {
        var detail = await documents.GetAsync(UserId, id, cancellationToken);
        return detail is null ? NotFound() : detail;
    }

    // Saves the user's edits and runs the checks again.
    [HttpPut("{id:int}/data")]
    public async Task<ActionResult<DocumentDetail>> UpdateData(
        int id, DocumentData data, CancellationToken cancellationToken)
    {
        var detail = await documents.UpdateDataAsync(UserId, id, data, cancellationToken);
        return detail is null ? NotFound() : detail;
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        bool deleted = await documents.DeleteAsync(UserId, id, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }

    [HttpGet("{id:int}/file")]
    public async Task<IActionResult> GetFile(int id, CancellationToken cancellationToken)
    {
        var detail = await documents.GetAsync(UserId, id, cancellationToken);
        var file = await documents.GetFileAsync(UserId, id, cancellationToken);
        if (detail is null || file is null)
            return NotFound();

        return File(file.Bytes, detail.ContentType);
    }

    [HttpGet("export.csv")]
    public async Task<IActionResult> ExportHistory(
        [FromQuery] string? search, [FromQuery] DocumentType? type, [FromQuery] bool flaggedOnly,
        CancellationToken cancellationToken)
    {
        var list = await documents.ListAsync(UserId, search, type, flaggedOnly, cancellationToken);
        return CsvFile(CsvExporter.History(list), "documents.csv");
    }

    [HttpGet("{id:int}/export.csv")]
    public async Task<IActionResult> ExportDocument(int id, CancellationToken cancellationToken)
    {
        var detail = await documents.GetAsync(UserId, id, cancellationToken);
        if (detail is null)
            return NotFound();

        string name = Path.GetFileNameWithoutExtension(detail.FileName) + ".csv";
        return CsvFile(CsvExporter.Document(detail.Data), name);
    }

    private FileContentResult CsvFile(string csv, string fileName) =>
        File(Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
}
