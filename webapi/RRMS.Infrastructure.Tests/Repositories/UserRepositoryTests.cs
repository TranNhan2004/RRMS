using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;
using RRMS.Infrastructure.Repositories;
using Xunit;

namespace RRMS.Infrastructure.Tests.Repositories;

public class UserRepositoryTests
{
    [Fact]
    public async Task FindCurrentUserAsync_ShouldReturnSelectedRoleCodeAndName_WhenUserHasMultipleRoles()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new AppDbContext(options);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.org"
        };
        var admin = new Role
        {
            Id = Guid.NewGuid(),
            Code = "Admin",
            DisplayName = "Administrator"
        };
        var tenant = new Role
        {
            Id = Guid.NewGuid(),
            Code = "Tenant",
            DisplayName = "Resident"
        };
        context.Users.Add(user);
        context.Roles.AddRange(admin, tenant);
        context.UserRoles.AddRange(new UserRole
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RoleId = admin.Id
        }, new UserRole
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RoleId = tenant.Id
        });
        await context.SaveChangesAsync();
        var repository = new UserRepository(Mock.Of<Serilog.ILogger>(), context);

        // Act
        var result = await repository.FindCurrentUserAsync(user.Id, "tenant");

        // Assert
        result.Should().NotBeNull();
        result!.ActiveRoleCode.Should().Be("Tenant");
        result.ActiveRoleName.Should().Be("Resident");
    }

    [Fact]
    public async Task FindLocalBypassUserAsync_ShouldReturnAllAssignedRoleCodes_WhenActiveRoleCodeMatches()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new AppDbContext(options);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "User@Example.org",
            UserName = "alice"
        };
        var admin = new Role
        {
            Id = Guid.NewGuid(),
            Code = "Admin",
            DisplayName = "Administrator"
        };
        var tenant = new Role
        {
            Id = Guid.NewGuid(),
            Code = "Tenant",
            DisplayName = "Tenant"
        };
        context.Users.Add(user);
        context.Roles.AddRange(admin, tenant);
        context.UserRoles.AddRange(new UserRole
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RoleId = admin.Id
        }, new UserRole
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RoleId = tenant.Id
        });
        await context.SaveChangesAsync();
        var userRepository = new UserRepository(Mock.Of<Serilog.ILogger>(), context);

        // Act
        var result = await userRepository.FindLocalBypassUserAsync("user@example.org", " aDmIn ");

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(user.Id);
        result.UserName.Should().Be("alice");
        result.Email.Should().Be("User@Example.org");
        result.ActiveRole.Should().Be("Admin");
        result.Roles.Should().BeEquivalentTo("Admin", "Tenant");
    }

    [Fact]
    public async Task FindLocalBypassUserAsync_ShouldReturnNull_WhenRoleDisplayNameIsProvidedInsteadOfCode()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new AppDbContext(options);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.org"
        };
        var role = new Role
        {
            Id = Guid.NewGuid(),
            Code = "Admin",
            DisplayName = "Administrator"
        };
        context.Users.Add(user);
        context.Roles.Add(role);
        context.UserRoles.Add(new UserRole
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RoleId = role.Id
        });
        await context.SaveChangesAsync();
        var userRepository = new UserRepository(Mock.Of<Serilog.ILogger>(), context);

        // Act
        var result = await userRepository.FindLocalBypassUserAsync("user@example.org", "Administrator");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task FindLocalBypassUserAsync_ShouldReturnNull_WhenActiveRoleIsNotAssigned()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var context = new AppDbContext(options);
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = "user@example.org"
        };
        var role = new Role
        {
            Id = Guid.NewGuid(),
            Code = "Tenant",
            DisplayName = "Tenant"
        };
        context.Users.Add(user);
        context.Roles.Add(role);
        context.UserRoles.Add(new UserRole
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RoleId = role.Id
        });
        await context.SaveChangesAsync();
        var userRepository = new UserRepository(Mock.Of<Serilog.ILogger>(), context);

        // Act
        var result = await userRepository.FindLocalBypassUserAsync("user@example.org", "Admin");

        // Assert
        result.Should().BeNull();
    }
}
