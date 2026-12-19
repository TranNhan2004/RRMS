using RRMS.Application.Interfaces.Repositories.Users;
using RRMS.Application.Interfaces.Contexts;
using RRMS.Application.Interfaces.Services.Cache;
using RRMS.Application.Interfaces.Services.Users;
using RRMS.Application.Models.Users;
using RRMS.Application.Models.Common;
using RRMS.Domain.Constants.CacheKeys;
using RRMS.Domain.Exceptions;

namespace RRMS.Application.Services.Users;

public class UserQueryService : IUserQueryService
{
    private readonly Serilog.ILogger _logger;
    private readonly ICurrentUserContext _currentUserContext;
    private readonly IUserQueryRepository _userQueryRepository;
    private readonly ICacheService _cacheService;

    public UserQueryService(
        Serilog.ILogger logger,
        ICurrentUserContext currentUserContext,
        IUserQueryRepository userQueryRepository,
        ICacheService cacheService)
    {
        _logger = logger;
        _currentUserContext = currentUserContext;
        _userQueryRepository = userQueryRepository;
        _cacheService = cacheService;
    }

    public Task<FilterResult<GetFilteredUserResponseItemModel>> GetFilteredUsersAsync(
        GetFilteredUsersRequestModel request,
        CancellationToken cancellationToken = default)
    {
        return _userQueryRepository.FindFilteredUsersAsync(request, cancellationToken);
    }

    public async Task<GetCurrentUserResponseModel> GetCurrentUserAsync(CancellationToken cancellationToken = default)
    {
        var id = _currentUserContext.GetRequiredUserId();
        var activeRoleCode = _currentUserContext.ActiveRole!;
        var key = UserCacheKeys.GetCurrentUserKey(id.ToString());
        var cached = await _cacheService.GetAsync<GetCurrentUserResponseModel>(key, cancellationToken);
        if (cached is not null && !string.IsNullOrWhiteSpace(cached.ActiveRoleCode)
            && string.Equals(cached.ActiveRoleCode, activeRoleCode, StringComparison.OrdinalIgnoreCase))
        {
            _logger.Information("[UserQueryService]: Current user cache hit.");
            return cached;
        }

        _logger.Information("[UserQueryService]: Current user cache missed.");
        var user = await _userQueryRepository.FindCurrentUserAsync(id, activeRoleCode, cancellationToken)
            ?? throw new NotFoundException("User not found");

        await _cacheService.SetAsync(key, user, cancellationToken);
        return user;
    }
}
