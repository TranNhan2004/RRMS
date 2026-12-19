using RRMS.Application.Interfaces.Repositories.Users;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using RRMS.Application.Interfaces.Contexts;
using RRMS.Application.Models.Users;
using RRMS.Domain.Exceptions;
using RRMS.Domain.Constants.Authentication;
using RRMS.Application.Interfaces.Services.Cache;
using RRMS.Domain.Constants.CacheKeys;

namespace RRMS.Infrastructure.Contexts;

public class CurrentUserContext : ICurrentUserContext
{
    private readonly Serilog.ILogger _logger;
    private readonly IHttpContextAccessor _accessor;
    private readonly IHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private readonly IUserQueryRepository _userQueryRepository;
    private readonly ICacheService _cacheService;
    private readonly Lazy<LocalBypassUserResponseModel?> _localUser;

    public CurrentUserContext(
        Serilog.ILogger logger,
        IHttpContextAccessor accessor,
        IHostEnvironment environment,
        IConfiguration configuration,
        IUserQueryRepository userQueryRepository,
        ICacheService cacheService)
    {
        _logger = logger;
        _accessor = accessor;
        _environment = environment;
        _configuration = configuration;
        _userQueryRepository = userQueryRepository;
        _cacheService = cacheService;
        _localUser = new Lazy<LocalBypassUserResponseModel?>(FindLocalUser);
    }

    private bool UseLocalBypass => _environment.IsDevelopment()
        && !string.IsNullOrWhiteSpace(_configuration["LocalBypass:Email"])
        && !string.IsNullOrWhiteSpace(_configuration["LocalBypass:ActiveRoleCode"]);

    private ClaimsPrincipal? Principal => !UseLocalBypass && IsAuthenticated ? _accessor.HttpContext?.User : null;

    private LocalBypassUserResponseModel? FindLocalUser()
    {
        var email = _configuration["LocalBypass:Email"];
        var activeRoleCode = _configuration["LocalBypass:ActiveRoleCode"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(activeRoleCode))
        {
            return null;
        }

        var key = UserCacheKeys.LocalBypassUserKey(email, activeRoleCode);
        var cached = _cacheService.GetAsync<LocalBypassUserResponseModel>(key).GetAwaiter().GetResult();
        if (cached is not null)
        {
            _logger.Information("[CurrentUserContext]: Local bypass user cache hit.");
            return cached;
        }

        _logger.Information("[CurrentUserContext]: Local bypass user cache missed.");
        var user = _userQueryRepository.FindLocalBypassUserAsync(email, activeRoleCode).GetAwaiter().GetResult();

        if (user is not null)
        {
            _cacheService.SetAsync(key, user).GetAwaiter().GetResult();
        }

        return user;
    }

    public Guid? UserId => UseLocalBypass
        ? _localUser.Value?.Id is Guid id && id != Guid.Empty ? id : null
        : Guid.TryParse(Principal?.FindFirstValue(AuthenticationClaimTypes.Subject), out var userId) && userId != Guid.Empty ? userId : null;
    public string? Email => UseLocalBypass ?
        _localUser.Value?.Email : Principal?.FindFirstValue("email");

    public string? UserName => UseLocalBypass ?
        _localUser.Value?.UserName : Principal?.FindFirstValue(AuthenticationClaimTypes.UserName);

    public string? ActiveRole => UseLocalBypass ?
        _localUser.Value?.ActiveRole : Principal?.FindFirstValue(AuthenticationClaimTypes.ActiveRole);

    public string? SessionReference => Principal?.FindFirstValue(AuthenticationClaimTypes.SessionReference);

    public IReadOnlyList<string> Roles => UseLocalBypass
        ? _localUser.Value?.Roles ?? []
        : Principal?.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray() ?? [];

    public bool IsAuthenticated => _accessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public Guid GetRequiredUserId() => UserId ?? throw new UnauthorizedException(
        UseLocalBypass ? "Local bypass user identifier is unavailable." : "Authenticated user identifier is unavailable.");
}
