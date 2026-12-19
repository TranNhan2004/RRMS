using RRMS.Application.Interfaces.Repositories.Roles;
using RRMS.Application.Interfaces.Repositories.UserCredentials;
using RRMS.Application.Interfaces.Repositories.UserIdentities;
using RRMS.Application.Interfaces.Repositories.UserProfiles;
using RRMS.Application.Interfaces.Repositories.UserRoles;
using RRMS.Application.Interfaces.Repositories.Users;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Application.Models.Authentication;
using RRMS.Application.Interfaces.Services.Authentication;
using RRMS.Domain.Entities;
using RRMS.Domain.Constants.Uam;
using RRMS.Domain.Enums.Uam;
using RRMS.Domain.Enums.Users;
using RRMS.Domain.Exceptions;

namespace RRMS.Infrastructure.Services.Authentication;

/// <summary>
/// Coordinates authentication-related account lookups and account creation through repositories.
/// It commits new verified users and Google identities through the unit of work.
/// </summary>
public class AuthenticationDataService : IAuthenticationDataService
{
    private readonly IUserQueryRepository _userQueryRepository;
    private readonly IUserCommandRepository _userCommandRepository;
    private readonly IUserCredentialQueryRepository _userCredentialQueryRepository;
    private readonly IUserCredentialCommandRepository _userCredentialCommandRepository;
    private readonly IUserProfileCommandRepository _userProfileCommandRepository;
    private readonly IUserIdentityQueryRepository _userIdentityQueryRepository;
    private readonly IUserIdentityCommandRepository _userIdentityCommandRepository;
    private readonly IUserRoleQueryRepository _userRoleQueryRepository;
    private readonly IUserRoleCommandRepository _userRoleCommandRepository;
    private readonly IRoleQueryRepository _roleQueryRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AuthenticationDataService(
        IUserQueryRepository userQueryRepository,
        IUserCommandRepository userCommandRepository,
        IUserCredentialQueryRepository userCredentialQueryRepository,
        IUserCredentialCommandRepository userCredentialCommandRepository,
        IUserProfileCommandRepository userProfileCommandRepository,
        IUserIdentityQueryRepository userIdentityQueryRepository,
        IUserIdentityCommandRepository userIdentityCommandRepository,
        IUserRoleQueryRepository userRoleQueryRepository,
        IUserRoleCommandRepository userRoleCommandRepository,
        IRoleQueryRepository roleQueryRepository,
        IUnitOfWork unitOfWork)
    {
        _userQueryRepository = userQueryRepository;
        _userCommandRepository = userCommandRepository;
        _userCredentialQueryRepository = userCredentialQueryRepository;
        _userCredentialCommandRepository = userCredentialCommandRepository;
        _userProfileCommandRepository = userProfileCommandRepository;
        _userIdentityQueryRepository = userIdentityQueryRepository;
        _userIdentityCommandRepository = userIdentityCommandRepository;
        _userRoleQueryRepository = userRoleQueryRepository;
        _userRoleCommandRepository = userRoleCommandRepository;
        _roleQueryRepository = roleQueryRepository;
        _unitOfWork = unitOfWork;
    }

    public Task<IReadOnlyList<UserCredential>> FindCredentialsAsync(string identity, CancellationToken cancellationToken = default) =>
        _userCredentialQueryRepository.FindByIdentityAsync(identity, cancellationToken);

    public Task<IReadOnlyList<GetEligibleRoleResponseModel>> FindEligibleRoleDetailsAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _userRoleQueryRepository.FindEligibleRoleDetailsAsync(userId, cancellationToken);

    public Task<IReadOnlyList<string>> FindEligibleRolesAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _userRoleQueryRepository.FindEligibleRoleCodesAsync(userId, cancellationToken);

    public Task<User?> FindUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _userQueryRepository.FindFirstByConditionAsync(
            user => user.Id == userId, cancellationToken: cancellationToken);

    public Task<bool> FindEmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
        _userQueryRepository.FindEmailExistsAsync(email, cancellationToken);

    public async Task CreateVerifiedUserAsync(string email, string passwordHash, CancellationToken cancellationToken = default)
    {
        if (await FindEmailExistsAsync(email, cancellationToken))
        {
            throw new InvalidOperationException("Registration cannot be completed.");
        }

        var role = await _roleQueryRepository.FindByCodeAsync(RoleCodes.Tenant, cancellationToken)
            ?? throw new InvalidOperationException("Default registration role is unavailable.");
        var user = NewUser(email);
        _userCommandRepository.Add(user);
        _userCredentialCommandRepository.Add(new UserCredential
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            PasswordHash = passwordHash
        });
        _userProfileCommandRepository.Add(new UserProfile
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id
        });
        _userRoleCommandRepository.Add(new UserRole
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            RoleId = role.Id
        });
        await _unitOfWork.SaveChangesAsync(user.Id.ToString(), cancellationToken);
    }

    public async Task<Guid> ResolveGoogleUserAsync(string subject, string? email, bool emailVerified, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 255)
        {
            throw new UnauthorizedException("Invalid Google identity.");
        }

        var existing = await _userIdentityQueryRepository.FindGoogleUserIdAsync(subject, cancellationToken);

        if (existing.HasValue)
        {
            return existing.Value;
        }

        if (!emailVerified || string.IsNullOrWhiteSpace(email) || email.Length > 255)
        {
            throw new UnauthorizedException("A verified Google email is required.");
        }

        var normalized = email.Trim().ToLowerInvariant();
        if (await FindEmailExistsAsync(normalized, cancellationToken))
        {
            throw new ConflictException("Sign in to your existing account to link Google.");
        }

        var role = await _roleQueryRepository.FindByCodeAsync(RoleCodes.Tenant, cancellationToken)
            ?? throw new InvalidOperationException("Default registration role is unavailable.");
        var user = NewUser(normalized);
        _userCommandRepository.Add(user);
        _userProfileCommandRepository.Add(new UserProfile
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id
        });
        _userRoleCommandRepository.Add(new UserRole
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            RoleId = role.Id
        });
        _userIdentityCommandRepository.Add(new UserIdentity
        {
            Id = Guid.CreateVersion7(),
            UserId = user.Id,
            Provider = UserIdentityProvider.Google,
            ProviderSubject = subject
        });
        await _unitOfWork.SaveChangesAsync(user.Id.ToString(), cancellationToken);
        return user.Id;
    }

    private static User NewUser(string email) => new()
    {
        Id = Guid.CreateVersion7(),
        Email = email,
        Status = UserStatus.Active,
        IsEmailVerified = true
    };
}
