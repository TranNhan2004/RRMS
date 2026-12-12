using AwesomeAssertions;
using RRMS.Api.Dtos.Common;
using RRMS.Api.Dtos.V1.Users;
using RRMS.Domain.Exceptions;
using Xunit;

namespace RRMS.Api.Tests.Dtos;

public class UserFilterRequestTests
{
    [Fact]
    public void ToModel_ShouldRejectUnknownField_WhenFilterFieldIsNotAllowed()
    {
        // Arrange
        var request = new GetFilteredUsersRequest
        {
            FilterCriteria = [new FilterCriterionRequest { FieldName = "password", Operator = "Equals", Values = ["x"] }]
        };

        // Act
        var action = () => GetFilteredUsersRequest.ToModel(request);

        // Assert
        action.Should().Throw<UnprocessableEntityException>();
    }

    [Fact]
    public void ToModel_ShouldPreserveSort_WhenFieldIsAllowed()
    {
        // Arrange
        var request = new GetFilteredUsersRequest
        {
            SortFields = [new SortFieldRequest { FieldName = "email", IsAscending = false }]
        };

        // Act
        var result = GetFilteredUsersRequest.ToModel(request);

        // Assert
        result.SortFields.Should().ContainSingle().Which.FieldName.Should().Be("email");
        result.SortFields[0].IsAscending.Should().BeFalse();
    }
}
