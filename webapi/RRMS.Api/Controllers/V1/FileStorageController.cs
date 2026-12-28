using Microsoft.AspNetCore.RateLimiting;
using RRMS.Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RRMS.Api.Dtos.Common;
using RRMS.Api.Dtos.V1.FileStorages;
using RRMS.Application.Interfaces.Services.FileStorages;

namespace RRMS.Api.Controllers.V1;

[EnableRateLimiting(RateLimiterPolicies.Standard)]
[Route("api/v{version:apiVersion}/file-storages")]
[ApiVersion("1.0")]
[ApiController]
[Authorize]
public class FileStorageController : ControllerBase
{
    private readonly IFileStorageQueryService _fileStorageQueryService;

    public FileStorageController(IFileStorageQueryService fileStorageQueryService)
    {
        _fileStorageQueryService = fileStorageQueryService;
    }

    [HttpPost("view")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(GetFileUrlsResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ValidationProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(ErrorResponse))]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity, Type = typeof(ErrorResponse))]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ErrorResponse))]
    public async Task<IActionResult> GetViewUrlAsync(
        [FromBody] GetFileUrlsRequest request,
        CancellationToken cancellationToken = default)
    {
        var model = GetFileUrlsRequest.ToModel(request);
        var result = await _fileStorageQueryService.GetPresignedViewUrlAsync(model, cancellationToken);
        var dtoResponse = GetFileUrlsResponse.FromModel(result);
        return Ok(dtoResponse);
    }

    [HttpPost("download")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(GetFileUrlsResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(ValidationProblemDetails))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(ErrorResponse))]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity, Type = typeof(ErrorResponse))]
    [ProducesResponseType(StatusCodes.Status500InternalServerError, Type = typeof(ErrorResponse))]
    public async Task<IActionResult> GetDownloadUrlAsync(
        [FromBody] GetFileUrlsRequest request,
        CancellationToken cancellationToken = default)
    {
        var model = GetFileUrlsRequest.ToModel(request);
        var result = await _fileStorageQueryService.GetPresignedDownloadUrlAsync(model, cancellationToken);
        var dtoResponse = GetFileUrlsResponse.FromModel(result);
        return Ok(dtoResponse);
    }
}
