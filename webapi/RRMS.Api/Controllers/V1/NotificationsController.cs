using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using RRMS.Api.Dtos.Common;
using RRMS.Api.Dtos.V1.Notifications;
using RRMS.Application.Interfaces.Services.Notifications;
using RRMS.Domain.Constants.Policies;

namespace RRMS.Api.Controllers.V1;

[EnableRateLimiting(RateLimiterPolicies.Standard)]
[Route("api/v{version:apiVersion}/notifications")]
[ApiVersion("1.0")]
[ApiController]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly INotificationQueryService _notificationQueryService;
    private readonly INotificationCommandService _notificationCommandService;

    public NotificationsController(
        INotificationQueryService notificationQueryService,
        INotificationCommandService notificationCommandService)
    {
        _notificationQueryService = notificationQueryService;
        _notificationCommandService = notificationCommandService;
    }

    [HttpPost("latest")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IReadOnlyList<GetLatestNotificationResponse>))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity, Type = typeof(ErrorResponse))]
    public async Task<IActionResult> GetLatestNotificationForUserAsync(
        [FromBody] GetLatestNotificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var model = GetLatestNotificationRequest.ToModel(request);
        var result = await _notificationQueryService.GetLatestNotificationForUserAsync(model, cancellationToken);
        var response = result.Select(GetLatestNotificationResponse.FromModel).ToArray();
        return Ok(response);
    }

    [HttpPost("all")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(GetAllNotificationsResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity, Type = typeof(ErrorResponse))]
    public async Task<IActionResult> GetAllNotificationsAsync(
        [FromBody] GetAllNotificationsRequest request,
        CancellationToken cancellationToken = default)
    {
        var model = GetAllNotificationsRequest.ToModel(request);
        var result = await _notificationQueryService.GetAllNotificationsAsync(model, cancellationToken);
        var response = GetAllNotificationsResponse.FromModel(result);
        return Ok(response);
    }

    [HttpPatch("mark-as-read")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(MarkNotificationReadResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(ErrorResponse))]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity, Type = typeof(ErrorResponse))]
    public async Task<IActionResult> MarkNotificationReadAsync(
        [FromBody] MarkNotificationReadRequest request,
        CancellationToken cancellationToken = default)
    {
        var model = MarkNotificationReadRequest.ToModel(request);
        var result = await _notificationCommandService.MarkNotificationReadAsync(model, cancellationToken);
        var response = MarkNotificationReadResponse.FromModel(result);
        return Ok(response);
    }
}
