using RRMS.Application.Models.Common;
using RRMS.Domain.Enums.Users;

namespace RRMS.Application.Models.Users;

public class GetFilteredUsersRequestModel : FilterQuery<GetFilteredUserResponseItemModel>
{
    public override FilterQueryMap<GetFilteredUserResponseItemModel> GetFilterQueryMap() =>
        new FilterQueryMap<GetFilteredUserResponseItemModel>()
            .Map("userName", x => x.UserName)
            .Map("email", x => x.Email)
            .Map("firstName", x => x.FirstName)
            .Map("lastName", x => x.LastName)
            .Map("status", x => x.Status)
            .Map("role.displayName", x => x.Roles.Select(role => role.DisplayName))
            .Map("sex", x => x.Sex)
            .Map("birthDate", x => x.BirthDate)
            .Map("id", x => x.Id);
}

public class GetFilteredUserResponseItemModel
{
    public Guid Id { get; init; }
    public string? UserName { get; init; }
    public string Email { get; init; } = null!;
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public UserStatus Status { get; init; }
    public List<GetFilteredUserRoleResponseModel> Roles { get; set; } = [];
    public UserSex? Sex { get; init; }
    public DateOnly? BirthDate { get; init; }
}

public class GetFilteredUserRoleResponseModel
{
    public string Code { get; init; } = null!;
    public string DisplayName { get; init; } = null!;
}
