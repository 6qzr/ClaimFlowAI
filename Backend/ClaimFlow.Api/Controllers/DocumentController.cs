using ClaimFlow.Api.DTOs;
using ClaimFlow.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ClaimFlow.Api.Controllers;

// Document upload for a claim (T3).
[ApiController]
[Route("api/documents")]
public class DocumentController(DocumentService documents) : ControllerBase
{
    [HttpPost("claims/{claimId:guid}/documents")]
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
}
