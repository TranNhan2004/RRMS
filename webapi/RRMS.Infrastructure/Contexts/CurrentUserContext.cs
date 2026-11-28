using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using RRMS.Application.Interfaces.Contexts;
using RRMS.Application.Models.Users;
using RRMS.Domain.Exceptions;
using RRMS.Domain.Constants.Authentication;
using RRMS.Application.Interfaces.Services.Users;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Application.Interfaces.Services.Cache;
using RRMS.Domain.Constants.CacheKeys;

namespace RRMS.Infrastructure.Contexts;

public class CurrentUserContext : ICurrentUserContext
{
    private readonly Serilog.ILogger _logger;
    private readonly IHttpContextAccessor _accessor;
    private readonly IHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private readonly IUserRepository _userRepository;
    private readonly ICacheService _cacheService;
    private readonly Lazy<LocalBypassUserResponseModel?> _localUser;

    public CurrentUserContext(
        Serilog.ILogger logger,
        IHttpContextAccessor accessor,
        IHostEnvironment environment,
        IConfiguration configuration,
        IUserRepository userRepository,
        ICacheService cacheService)
    {
        _logger = logger;
        _accessor = accessor;
        _environment = environment;
        _configuration = configuration;
        _userRepository = userRepository;
        _cacheService = cacheService;
        _localUser = new Lazy<LocalBypassUserResponseModel?>(FindLocalUser);
    }

    private ClaimsPrincipal? Principal => !_environment.IsDevelopment() && IsAuthenticated ? _accessor.HttpContext?.User : null;

    private LocalBypassUserResponseModel? FindLocalUser()
    {
        var email = _configuration["LocalBypass:Email"];
        var roleName = _configuration["LocalBypass:RoleName"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(roleName))
        {
            return null;
        }

        var key = UserCacheKeys.LocalBypassUserKey(email, roleName);
        var cached = _cacheService.GetAsync<LocalBypassUserResponseModel>(key).GetAwaiter().GetResult();
        if (cached is not null)
        {
            _logger.Information("[CurrentUserContext]: Local bypass user cache hit.");
            return cached;
        }

        _logger.Information("[CurrentUserContext]: Local bypass user cache missed.");
        var user = _userRepository.FindLocalBypassUserAsync(email, roleName).GetAwaiter().GetResult();

        if (user is not null)
        {
            _cacheService.SetAsync(key, user).GetAwaiter().GetResult();
        }

        return user;
    }

    public Guid? UserId => _environment.IsDevelopment()
        ? _localUser.Value?.Id is Guid id && id != Guid.Empty ? id : null
        : Guid.TryParse(Principal?.FindFirstValue(AuthenticationClaimTypes.Subject), out var userId) && userId != Guid.Empty ? userId : null;
    public string? Email => _environment.IsDevelopment() ?
        _localUser.Value?.Email : Principal?.FindFirstValue("email");

    public string? UserName => _environment.IsDevelopment() ?
        _localUser.Value?.UserName : Principal?.FindFirstValue(AuthenticationClaimTypes.UserName);

    public string? ActiveRole => _environment.IsDevelopment() ?
        _localUser.Value?.ActiveRole : Principal?.FindFirstValue(AuthenticationClaimTypes.ActiveRole);

    public string? SessionReference => Principal?.FindFirstValue(AuthenticationClaimTypes.SessionReference);

    public IReadOnlyList<string> Roles => _environment.IsDevelopment()
        ? _localUser.Value?.Roles ?? []
        : Principal?.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray() ?? [];

    public bool IsAuthenticated => _accessor.HttpContext?.User.Identity?.IsAuthenticated == true;

    public Guid GetRequiredUserId() => UserId ?? throw new UnauthorizedException(
        _environment.IsDevelopment() ? "Local bypass user identifier is unavailable." : "Authenticated user identifier is unavailable.");
}
