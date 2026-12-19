using RRMS.Application.Interfaces.Repositories.UserIdentities;
using RRMS.Application.Interfaces.Repositories.Users;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Application.Interfaces.Services.Authentication;
using RRMS.Domain.Entities;
using RRMS.Domain.Enums.Uam;
using RRMS.Domain.Enums.Users;
using RRMS.Domain.Exceptions;

namespace RRMS.Infrastructure.Services.Authentication;

/// <summary>
/// Links a Google identity to an existing user after checking the verified email and existing links.
/// </summary>
public class GoogleIdentityCommandService : IGoogleIdentityCommandService
{
    private readonly IUserCommandRepository _userCommandRepository;
    private readonly IUserIdentityQueryRepository _userIdentityQueryRepository;
    private readonly IUserIdentityCommandRepository _userIdentityCommandRepository;
    private readonly IUnitOfWork _unitOfWork;

    public GoogleIdentityCommandService(IUserCommandRepository userCommandRepository, IUserIdentityQueryRepository userIdentityQueryRepository, IUserIdentityCommandRepository userIdentityCommandRepository, IUnitOfWork unitOfWork)
    {
        _userCommandRepository = userCommandRepository;
        _userIdentityQueryRepository = userIdentityQueryRepository;
        _userIdentityCommandRepository = userIdentityCommandRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task LinkAsync(
        Guid userId,
        string subject,
        string? email,
        bool emailVerified,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 255 || !emailVerified || string.IsNullOrWhiteSpace(email))
        {
            throw new UnauthorizedException("A verified Google identity is required.");
        }

        var user = await _userCommandRepository.FindFirstByConditionAsync(
            user => user.Id == userId, trackChanges: false, cancellationToken: cancellationToken);
        if (user == null || !user.IsEmailVerified || user.Status != UserStatus.Active ||
            !string.Equals(user.Email, email.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedException("Google identity cannot be linked to this account.");
        }

        if (await _userIdentityQueryRepository.FindGoogleLinkExistsAsync(userId, subject, cancellationToken))
        {
            throw new ConflictException("Google identity is already linked.");
        }

        _userIdentityCommandRepository.Add(new UserIdentity
        {
            Id = Guid.CreateVersion7(),
            UserId = userId,
            Provider = UserIdentityProvider.Google,
            ProviderSubject = subject
        });
        await _unitOfWork.SaveChangesAsync(userId.ToString(), cancellationToken);
    }
}
