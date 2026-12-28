using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RRMS.Api.Dtos.Common;
using RRMS.Api.Dtos.V1.Rooms;
using RRMS.Api.Extensions;
using RRMS.Application.Interfaces.Services.Rooms;

namespace RRMS.Api.Controllers.V1;

[EnableRateLimiting(RateLimiterPolicies.Standard)]
[Route("api/v{version:apiVersion}/rooms")]
[ApiVersion("1.0")]
[ApiController]
public class RoomController : ControllerBase
{
    private readonly IRoomQueryService _roomQueryService;

    public RoomController(IRoomQueryService roomQueryService)
    {
        _roomQueryService = roomQueryService;
    }

    [HttpPost("all")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(GetFilteredRoomsForTenantResponse))]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity, Type = typeof(ErrorResponse))]
    public async Task<IActionResult> GetFilteredRoomsForTenantAsync(
        [FromBody] GetFilteredRoomsForTenantRequest request, CancellationToken cancellationToken = default)
    {
        var model = GetFilteredRoomsForTenantRequest.ToModel(request);
        var result = await _roomQueryService.GetFilteredRoomsForTenantAsync(model, cancellationToken);
        var dtoResponse = GetFilteredRoomsForTenantResponse.FromModel(result);
        return Ok(dtoResponse);
    }
}
