using RRMS.Application.Interfaces.Repositories.Roles;
using RRMS.Application.Interfaces.Repositories.UserCredentials;
using RRMS.Application.Interfaces.Repositories.UserIdentities;
using RRMS.Application.Interfaces.Repositories.UserProfiles;
using RRMS.Application.Interfaces.Repositories.UserRoles;
using RRMS.Application.Interfaces.Repositories.Users;
using System.Linq.Expressions;
using AwesomeAssertions;
using Moq;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Domain.Constants.Uam;
using RRMS.Domain.Entities;
using RRMS.Domain.Enums.Uam;
using RRMS.Domain.Exceptions;
using RRMS.Infrastructure.Services.Authentication;
using Xunit;

namespace RRMS.Infrastructure.Tests.Services.Authentication;

public class AuthenticationDataServiceTests
{
    private readonly Mock<IUserQueryRepository> _users = new();
    private readonly Mock<IUserCommandRepository> _usersCommand = new();
    private readonly Mock<IUserCredentialQueryRepository> _credentials = new();
    private readonly Mock<IUserCredentialCommandRepository> _credentialsCommand = new();
    private readonly Mock<IUserProfileCommandRepository> _profiles = new();
    private readonly Mock<IUserIdentityQueryRepository> _identities = new();
    private readonly Mock<IUserIdentityCommandRepository> _identitiesCommand = new();
    private readonly Mock<IUserRoleQueryRepository> _userRoles = new();
    private readonly Mock<IUserRoleCommandRepository> _userRolesCommand = new();
    private readonly Mock<IRoleQueryRepository> _roles = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    [Fact]
    public async Task FindUserAsync_ShouldReturnRequestedUser_WhenRepositoryContainsMultipleUsers()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var expected = new User
        {
            Id = userId
        };
        var candidates = new[]
        {
            new User
            {
                Id = Guid.NewGuid()
            },
            expected
        }.AsQueryable();
        using var cancellationSource = new CancellationTokenSource();
        _users.Setup(repository => repository.FindFirstByConditionAsync(
                It.IsAny<Expression<Func<User, bool>>>(), null, null, false, cancellationSource.Token))
            .ReturnsAsync((Expression<Func<User, bool>> condition, IReadOnlyList<Expression<Func<User, object?>>>? _,
                IReadOnlyList<(Expression<Func<User, object?>> Field, bool IsAscending)>? _, bool _, CancellationToken _) =>
                candidates.FirstOrDefault(condition.Compile()));

        // Act
        var result = await CreateService().FindUserAsync(userId, cancellationSource.Token);

        // Assert
        result.Should().BeSameAs(expected);
        _users.Verify(repository => repository.FindFirstByConditionAsync(
            It.IsAny<Expression<Func<User, bool>>>(), null, null, false, cancellationSource.Token), Times.Once);
    }

    [Fact]
    public async Task CreateVerifiedUserAsync_ShouldAddUserAndRelatedRecords_WhenEmailIsAvailable()
    {
        // Arrange
        var roleId = Guid.NewGuid();
        _roles.Setup(repository => repository.FindByCodeAsync(RoleCodes.Tenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Role
            {
                Id = roleId
            });
        User? createdUser = null;
        _usersCommand.Setup(repository => repository.Add(It.IsAny<User>()))
            .Callback<User>(user => createdUser = user);

        // Act
        await CreateService().CreateVerifiedUserAsync("user@example.org", "password-hash");

        // Assert
        createdUser.Should().NotBeNull();
        _credentialsCommand.Verify(repository => repository.Add(It.Is<UserCredential>(value => value.UserId == createdUser!.Id && value.PasswordHash == "password-hash")), Times.Once);
        _profiles.Verify(repository => repository.Add(It.Is<UserProfile>(value => value.UserId == createdUser!.Id)), Times.Once);
        _userRolesCommand.Verify(repository => repository.Add(It.Is<UserRole>(value => value.UserId == createdUser!.Id && value.RoleId == roleId)), Times.Once);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(createdUser!.Id.ToString(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateVerifiedUserAsync_ShouldNotWrite_WhenEmailAlreadyExists()
    {
        // Arrange
        _users.Setup(repository => repository.FindEmailExistsAsync("user@example.org", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        var action = () => CreateService().CreateVerifiedUserAsync("user@example.org", "hash");

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>();
        _usersCommand.Verify(repository => repository.Add(It.IsAny<User>()), Times.Never);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateVerifiedUserAsync_ShouldNotWrite_WhenDefaultRoleIsMissing()
    {
        // Arrange
        var service = CreateService();

        // Act
        var action = () => service.CreateVerifiedUserAsync("user@example.org", "hash");

        // Assert
        await action.Should().ThrowAsync<InvalidOperationException>();
        _usersCommand.Verify(repository => repository.Add(It.IsAny<User>()), Times.Never);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResolveGoogleUserAsync_ShouldReturnExistingUser_WhenSubjectIsLinked()
    {
        // Arrange
        var id = Guid.NewGuid();
        _identities.Setup(repository => repository.FindGoogleUserIdAsync("subject", It.IsAny<CancellationToken>())).ReturnsAsync(id);

        // Act
        var result = await CreateService().ResolveGoogleUserAsync("subject", null, false);

        // Assert
        result.Should().Be(id);
        _users.Verify(repository => repository.FindEmailExistsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResolveGoogleUserAsync_ShouldCreateRelatedIdentity_WhenSubjectAndEmailAreNew()
    {
        // Arrange
        _roles.Setup(repository => repository.FindByCodeAsync(RoleCodes.Tenant, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Role
            {
                Id = Guid.NewGuid()
            });

        // Act
        var id = await CreateService().ResolveGoogleUserAsync("subject", "USER@example.org", true);

        // Assert
        _usersCommand.Verify(repository => repository.Add(It.Is<User>(value => value.Id == id && value.Email == "user@example.org" && value.IsEmailVerified)), Times.Once);
        _identitiesCommand.Verify(repository => repository.Add(It.Is<UserIdentity>(value => value.UserId == id && value.Provider == UserIdentityProvider.Google && value.ProviderSubject == "subject")), Times.Once);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(id.ToString(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ResolveGoogleUserAsync_ShouldRejectLink_WhenEmailBelongsToExistingUser()
    {
        // Arrange
        _users.Setup(repository => repository.FindEmailExistsAsync("user@example.org", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        var action = () => CreateService().ResolveGoogleUserAsync("subject", "USER@example.org", true);

        // Assert
        await action.Should().ThrowAsync<ConflictException>();
        _identitiesCommand.Verify(repository => repository.Add(It.IsAny<UserIdentity>()), Times.Never);
        _unitOfWork.Verify(unit => unit.SaveChangesAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private AuthenticationDataService CreateService() => new(
        _users.Object,
        _usersCommand.Object,
        _credentials.Object,
        _credentialsCommand.Object,
        _profiles.Object,
        _identities.Object,
        _identitiesCommand.Object,
        _userRoles.Object,
        _userRolesCommand.Object,
        _roles.Object,
        _unitOfWork.Object);
}
