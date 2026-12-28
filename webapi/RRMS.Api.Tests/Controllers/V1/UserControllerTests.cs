using AwesomeAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moq;
using RRMS.Api.Controllers.V1;
using RRMS.Api.Dtos.V1.Users;
using RRMS.Application.Interfaces.Services.Users;
using RRMS.Application.Models.Addresses;
using RRMS.Application.Models.Users;
using RRMS.Domain.Constants.Uam;
using Xunit;

namespace RRMS.Api.Tests.Controllers.V1;

public class UserControllerTests
{
    [Fact]
    public async Task GetCurrentUserAsync_ShouldReturnUserAndProfile_WhenUserExists()
    {
        // Arrange
        var id = Guid.NewGuid();
        var addressLineId = Guid.NewGuid();
        var wardId = Guid.NewGuid();
        var provinceId = Guid.NewGuid();
        var service = new Mock<IUserQueryService>();
        service.Setup(x => x.GetCurrentUserAsync(CancellationToken.None)).ReturnsAsync(new GetCurrentUserResponseModel
        {
            Id = id,
            UserName = "alice",
            Email = "alice@example.com",
            ActiveRoleCode = "Admin",
            ActiveRoleName = "Administrator",
            Profile = new GetCurrentUserProfileResponseModel
            {
                FirstName = "Alice",
                AddressLine = new GetAddressLineDetailsResponseModel
                {
                    AddressLineId = addressLineId,
                    AddressLineDetails = "123 Main Street",
                    WardId = wardId,
                    WardName = "Ward",
                    ProvinceId = provinceId,
                    ProvinceName = "Province"
                }
            }
        });
        var controller = new UserController(service.Object, Mock.Of<IUserCommandService>());

        // Act
        var result = await controller.GetCurrentUserAsync();
        var authorization = (AuthorizeAttribute)Attribute.GetCustomAttribute(
            typeof(UserController).GetMethod(nameof(UserController.GetFilteredUsersAsync))!,
            typeof(AuthorizeAttribute))!;

        // Assert
        authorization.Roles!.Split(',').Should().BeEquivalentTo(RoleCodes.Admin, RoleCodes.SuperAdmin);
        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ok.Value.Should().BeOfType<GetCurrentUserResponse>().Subject;
        response.Id.Should().Be(id);
        response.Email.Should().Be("alice@example.com");
        response.ActiveRoleCode.Should().Be("Admin");
        response.ActiveRoleName.Should().Be("Administrator");
        response.Profile!.FirstName.Should().Be("Alice");
        response.Profile.AddressLine.Should().BeEquivalentTo(new
        {
            AddressLineId = addressLineId,
            AddressLineDetails = "123 Main Street",
            WardId = wardId,
            WardName = "Ward",
            ProvinceId = provinceId,
            ProvinceName = "Province"
        });
        service.Verify(x => x.GetCurrentUserAsync(CancellationToken.None), Times.Once);
    }
    [Fact]
    public void FromModel_ShouldReturnNullAddressLine_WhenProfileHasNoAddress()
    {
        // Arrange
        var model = new GetCurrentUserProfileResponseModel();

        // Act
        var response = GetCurrentUserProfileResponse.FromModel(model);

        // Assert
        response.AddressLine.Should().BeNull();
    }

    [Fact]
    public async Task SetUserNameAsync_ShouldReturnUpdatedUserName_WhenServiceSucceeds()
    {
        // Arrange
        var commandService = new Mock<IUserCommandService>();
        commandService.Setup(value => value.SetUserNameAsync(It.IsAny<SetUserNameRequestModel>(), CancellationToken.None))
            .ReturnsAsync(new SetUserNameResponseModel
            {
                UserName = "alice"
            });
        var controller = new UserController(Mock.Of<IUserQueryService>(), commandService.Object);
        var request = new SetUserNameRequest
        {
            UserName = "alice"
        };

        // Act
        var result = await controller.SetUserNameAsync(request);

        // Assert
        var response = result.Should().BeOfType<OkObjectResult>().Subject.Value.Should().BeOfType<SetUserNameResponse>().Subject;
        response.UserName.Should().Be("alice");
        commandService.Verify(value => value.SetUserNameAsync(It.Is<SetUserNameRequestModel>(model => model.UserName == "alice"), CancellationToken.None), Times.Once);
    }
}
