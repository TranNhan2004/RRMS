using RRMS.Api.Dtos.Common;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.Users;
using RRMS.Domain.Utils;

namespace RRMS.Api.Dtos.V1.Users;

public class GetFilteredUsersResponse : FilterResponse<GetFilteredUserResponseItem>
{
    public static GetFilteredUsersResponse FromModel(FilterResult<GetFilteredUserResponseItemModel> result) => new()
    {
        Items = [.. result.Items.Select(GetFilteredUserResponseItem.FromModel)],
        CurrentPage = result.CurrentPage,
        ItemsPerPage = result.ItemsPerPage,
        TotalItems = result.TotalItems,
        TotalPages = result.TotalPages
    };
}

public class GetFilteredUserResponseItem
{
    public string? UserName { get; init; }
    public string Email { get; init; } = null!;
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public string Status { get; init; } = null!;
    public List<GetFilteredUserRoleResponse> Roles { get; init; } = [];
    public string? Sex { get; init; }
    public DateOnly? BirthDate { get; init; }

    public static GetFilteredUserResponseItem FromModel(GetFilteredUserResponseItemModel model) => new()
    {
        UserName = model.UserName,
        Email = model.Email,
        FirstName = model.FirstName,
        LastName = model.LastName,
        Status = EnumUtils.ToString(model.Status),
        Roles = [.. model.Roles.Select(GetFilteredUserRoleResponse.FromModel)],
        Sex = EnumUtils.ToString(model.Sex),
        BirthDate = model.BirthDate
    };
}

public class GetFilteredUserRoleResponse
{
    public string Code { get; init; } = null!;
    public string DisplayName { get; init; } = null!;

    public static GetFilteredUserRoleResponse FromModel(GetFilteredUserRoleResponseModel model) => new()
    {
        Code = model.Code,
        DisplayName = model.DisplayName
    };
}
