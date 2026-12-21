using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Filters;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

// Document upload, replacement and the combined checklist for a claim (T3).
[ApiController]
[SignedIn]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[Route("api/documents")]
public class DocumentController(DocumentService documents) : ControllerBase
{
    // The storage refuses anything over 10 MB; this stops much larger requests before they
    // are read at all. The extra megabyte leaves room for the multipart form around the file.
    private const long MaxRequestBytes = LocalDocumentStorage.MaxBytes + 1024 * 1024;

    [HttpPost("claims/{claimId:guid}/documents")]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<ActionResult<DocumentResponse>> Upload(Guid claimId, [FromForm] string documentTypeCode, IFormFile file)
    {
        if (string.IsNullOrWhiteSpace(documentTypeCode))
        {
            return Problem("Choose which document this file is.", statusCode: StatusCodes.Status400BadRequest);
        }

        await using var content = file.OpenReadStream();
        var result = await documents.UploadAsync(claimId, documentTypeCode.Trim(), file.FileName, content);
        if (result == null)
        {
            return NotFound();
        }

        return result.Document != null
            ? StatusCode(StatusCodes.Status201Created, result.Document)
            : Problem(result.ErrorCode, statusCode: StatusCodes.Status400BadRequest);
    }

    // Uploads a new version of a document, for example after "needs replacement".
    [HttpPost("{documentId:guid}/files")]
    [RequestSizeLimit(MaxRequestBytes)]
    public async Task<ActionResult<DocumentResponse>> Replace(Guid documentId, IFormFile file)
    {
        await using var content = file.OpenReadStream();
        var result = await documents.ReplaceAsync(documentId, file.FileName, content);
        if (result == null)
        {
            return NotFound();
        }

        if (result.ErrorCode == DocumentService.ReplacedAtTheSameTime)
        {
            return Problem(result.ErrorCode, statusCode: StatusCodes.Status409Conflict);
        }

        return result.Document != null
            ? Ok(result.Document)
            : Problem(result.ErrorCode, statusCode: StatusCodes.Status400BadRequest);
    }

    // The claim's categories come in the query until T2 stores the confirmed components,
    // for example ?categories=windscreen,theft
    [HttpGet("claims/{claimId:guid}/checklist")]
    public async Task<ActionResult<List<ChecklistItemResponse>>> Checklist(Guid claimId, [FromQuery] string? categories)
    {
        var codes = (categories ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (codes.Length == 0)
        {
            return Problem("Give at least one claim category.", statusCode: StatusCodes.Status400BadRequest);
        }

        var result = await documents.GetChecklistAsync(claimId, codes);
        if (result == null)
        {
            return NotFound();
        }

        if (result.Items == null)
        {
            return Problem(result.ErrorCode, statusCode: StatusCodes.Status400BadRequest);
        }

        return result.Items;
    }

    // Same categories as the checklist, for example ?categories=windscreen,theft
    [HttpGet("claims/{claimId:guid}/readiness")]
    public async Task<ActionResult<ReadinessResponse>> Readiness(Guid claimId, [FromQuery] string? categories)
    {
        var codes = (categories ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (codes.Length == 0)
        {
            return Problem("Give at least one claim category.", statusCode: StatusCodes.Status400BadRequest);
        }

        var result = await documents.GetReadinessAsync(claimId, codes);
        if (result == null)
        {
            return NotFound();
        }

        if (result.Readiness == null)
        {
            return Problem(result.ErrorCode, statusCode: StatusCodes.Status400BadRequest);
        }

        return result.Readiness;
    }
}
