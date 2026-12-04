using RRMS.Application.Models.Authentication;

namespace RRMS.Api.Dtos.V1.Authentication;

public class LoginResponse
{
    public string State { get; init; } = string.Empty;
    public Guid? UserId { get; init; }
    public string? UserName { get; init; }
    public string? ActiveRole { get; init; }
    public DateTimeOffset? PendingExpiresAt { get; init; }
    public IReadOnlyList<GetEligibleRoleResponse>? EligibleRoles { get; init; }
    public static LoginResponse FromModel(AuthenticationResultResponseModel model) => new()
    {
        State = model.State,
        UserId = model.UserId,
        UserName = model.UserName,
        ActiveRole = model.ActiveRole,
        EligibleRoles = model.Roles?.Select(GetEligibleRoleResponse.FromModel).ToArray(),
        PendingExpiresAt = model.PendingExpiresAt
    };
}

public class GetEligibleRoleResponse
{
    public string Code { get; init; } = null!;
    public string DisplayName { get; init; } = null!;

    public static GetEligibleRoleResponse FromModel(GetEligibleRoleResponseModel model) => new()
    {
        Code = model.Code,
        DisplayName = model.DisplayName
    };
}
