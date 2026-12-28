using RRMS.Infrastructure.Repositories.Users;
using RRMS.Infrastructure.Tests.Persistence;
using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using RRMS.Domain.Entities;
using RRMS.Application.Models.Users;
using RRMS.Application.Models.Common;
using RRMS.Domain.Enums.Common;
using RRMS.Infrastructure.Persistence;
using Xunit;

namespace RRMS.Infrastructure.Tests.Repositories;

public class UserRepositoryTests
{
    [Fact]
    public async Task FindFilteredUsersAsync_ShouldSortAndPaginateById_WhenUserNamesMatch()
    {
        // Arrange
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseInMemoryDatabase(databaseName).Options;
        await using var context = new RRMSCommandDbContext(options);
        var firstId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var secondId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        context.Users.AddRange(
            new User { Id = secondId, UserName = "same", Email = "b@example.org" },
            new User { Id = firstId, UserName = "same", Email = "a@example.org" });
        await context.SaveChangesAsync();
        using var queryContext = TestQueryContext.Create(context, databaseName);
        var repository = new UserQueryRepository(Mock.Of<Serilog.ILogger>(), queryContext);
        var request = new GetFilteredUsersRequestModel { CurrentPage = 2, ItemsPerPage = 1 };

        // Act
        var result = await repository.FindFilteredUsersAsync(request);

        // Assert
        result.TotalItems.Should().Be(2);
        result.Items.Should().ContainSingle().Which.Id.Should().Be(secondId);
    }

    [Fact]
    public async Task FindFilteredUsersAsync_ShouldPreserveRolesAndFilter_WhenUserHasMultipleRoles()
    {
        // Arrange
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseInMemoryDatabase(databaseName).Options;
        await using var context = new RRMSCommandDbContext(options);
        var user = new User { Id = Guid.NewGuid(), UserName = "alice", Email = "alice@example.org" };
        var superAdmin = new Role
        {
            Id = Guid.NewGuid(),
            Code = "SuperAdmin",
            DisplayName = "Super Admin",
            OrderNumber = 1
        };
        var admin = new Role
        {
            Id = Guid.NewGuid(),
            Code = "Admin",
            DisplayName = "Admin",
            OrderNumber = 2
        };
        var landlord = new Role
        {
            Id = Guid.NewGuid(),
            Code = "Landlord",
            DisplayName = "Landlord",
            OrderNumber = 3
        };
        var tenant = new Role
        {
            Id = Guid.NewGuid(),
            Code = "Tenant",
            DisplayName = "Tenant",
            OrderNumber = 4
        };
        context.Users.Add(user);
        context.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            UserName = "no-role",
            Email = "no-role@example.org"
        });
        context.Roles.AddRange(admin, tenant, superAdmin, landlord);
        context.UserRoles.AddRange(
            new UserRole { Id = Guid.NewGuid(), UserId = user.Id, RoleId = tenant.Id },
            new UserRole { Id = Guid.NewGuid(), UserId = user.Id, RoleId = landlord.Id },
            new UserRole { Id = Guid.NewGuid(), UserId = user.Id, RoleId = superAdmin.Id },
            new UserRole { Id = Guid.NewGuid(), UserId = user.Id, RoleId = admin.Id });
        await context.SaveChangesAsync();
        using var queryContext = TestQueryContext.Create(context, databaseName);
        var repository = new UserQueryRepository(Mock.Of<Serilog.ILogger>(), queryContext);
        var request = new GetFilteredUsersRequestModel
        {
            FilterCriteria = [new FilterCriterion
            {
                FieldName = "role.displayName",
                Operator = FilterOperator.Equals,
                Values = ["Tenant"]
            }]
        };

        // Act
        var result = await repository.FindFilteredUsersAsync(request);

        // Assert
        result.TotalItems.Should().Be(1);
        result.Items.Should().ContainSingle().Which.Roles.Should().SatisfyRespectively(
            role => { role.Code.Should().Be("SuperAdmin"); role.DisplayName.Should().Be("Super Admin"); },
            role => { role.Code.Should().Be("Admin"); role.DisplayName.Should().Be("Admin"); },
            role => { role.Code.Should().Be("Landlord"); role.DisplayName.Should().Be("Landlord"); },
            role => { role.Code.Should().Be("Tenant"); role.DisplayName.Should().Be("Tenant"); });
    }

    [Fact]
    public async Task FindCurrentUserAsync_ShouldReturnSelectedRoleCodeAndName_WhenUserHasMultipleRoles()
    {
        // Arrange
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseInMemoryDatabase(databaseName).Options;
        await using var context = new RRMSCommandDbContext(options);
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
        using var queryContext = TestQueryContext.Create(context, databaseName);
        var repository = new UserQueryRepository(Mock.Of<Serilog.ILogger>(), queryContext);

        // Act
        var result = await repository.FindCurrentUserAsync(user.Id, "tenant");

        // Assert
        result.Should().NotBeNull();
        result!.ActiveRoleCode.Should().Be("Tenant");
        result.ActiveRoleName.Should().Be("Resident");
    }

    [Fact]
    public async Task FindCurrentUserAsync_ShouldReturnAddressDetails_WhenProfileHasAddress()
    {
        // Arrange
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseInMemoryDatabase(databaseName).Options;
        await using var context = new RRMSCommandDbContext(options);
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
        var province = new Province
        {
            Id = Guid.NewGuid(),
            Name = "Province",
            ProvinceCode = "01",
            ShortName = "P",
            Code = "P",
            PlaceType = "Province",
            Country = "VN"
        };
        var ward = new Ward
        {
            Id = Guid.NewGuid(),
            Name = "Ward",
            WardCode = "001",
            ProvinceId = province.Id
        };
        var addressLine = new AddressLine
        {
            Id = Guid.NewGuid(),
            Details = "123 Main Street",
            WardId = ward.Id
        };
        context.AddRange(user, role, province, ward, addressLine);
        context.Add(new UserRole
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RoleId = role.Id
        });
        context.Add(new UserProfile
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            AddressLineId = addressLine.Id
        });
        await context.SaveChangesAsync();
        using var queryContext = TestQueryContext.Create(context, databaseName);
        var repository = new UserQueryRepository(Mock.Of<Serilog.ILogger>(), queryContext);

        // Act
        var result = await repository.FindCurrentUserAsync(user.Id, "Tenant");

        // Assert
        result!.Profile!.AddressLine.Should().BeEquivalentTo(new
        {
            AddressLineId = addressLine.Id,
            AddressLineDetails = addressLine.Details,
            WardId = ward.Id,
            WardName = ward.Name,
            ProvinceId = province.Id,
            ProvinceName = province.Name
        });
    }

    [Fact]
    public async Task FindCurrentUserAsync_ShouldReturnNullAddressLine_WhenProfileHasNoAddress()
    {
        // Arrange
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseInMemoryDatabase(databaseName).Options;
        await using var context = new RRMSCommandDbContext(options);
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
        context.AddRange(user, role);
        context.Add(new UserRole
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            RoleId = role.Id
        });
        context.Add(new UserProfile
        {
            Id = Guid.NewGuid(),
            UserId = user.Id
        });
        await context.SaveChangesAsync();
        using var queryContext = TestQueryContext.Create(context, databaseName);
        var repository = new UserQueryRepository(Mock.Of<Serilog.ILogger>(), queryContext);

        // Act
        var result = await repository.FindCurrentUserAsync(user.Id, "Tenant");

        // Assert
        result.Should().NotBeNull();
        result!.Profile.Should().NotBeNull();
        result.Profile!.AddressLine.Should().BeNull();
    }

    [Fact]
    public async Task FindLocalBypassUserAsync_ShouldReturnAllAssignedRoleCodes_WhenActiveRoleCodeMatches()
    {
        // Arrange
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseInMemoryDatabase(databaseName).Options;
        await using var context = new RRMSCommandDbContext(options);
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
        using var queryContext = TestQueryContext.Create(context, databaseName);
        var userRepository = new UserQueryRepository(Mock.Of<Serilog.ILogger>(), queryContext);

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
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseInMemoryDatabase(databaseName).Options;
        await using var context = new RRMSCommandDbContext(options);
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
        using var queryContext = TestQueryContext.Create(context, databaseName);
        var userRepository = new UserQueryRepository(Mock.Of<Serilog.ILogger>(), queryContext);

        // Act
        var result = await userRepository.FindLocalBypassUserAsync("user@example.org", "Administrator");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task FindLocalBypassUserAsync_ShouldReturnNull_WhenActiveRoleIsNotAssigned()
    {
        // Arrange
        var databaseName = Guid.NewGuid().ToString();
        var options = new DbContextOptionsBuilder<RRMSCommandDbContext>().UseInMemoryDatabase(databaseName).Options;
        await using var context = new RRMSCommandDbContext(options);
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
        using var queryContext = TestQueryContext.Create(context, databaseName);
        var userRepository = new UserQueryRepository(Mock.Of<Serilog.ILogger>(), queryContext);

        // Act
        var result = await userRepository.FindLocalBypassUserAsync("user@example.org", "Admin");

        // Assert
        result.Should().BeNull();
    }
}
