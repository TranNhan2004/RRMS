using RRMS.Application.Models.Users;

namespace RRMS.Api.Dtos.V1.Users;

public class GetCurrentUserResponse
{
    public Guid Id { get; init; }
    public string? UserName { get; init; }
    public string Email { get; init; } = null!;
    public string ActiveRoleCode { get; init; } = null!;
    public string ActiveRoleName { get; init; } = null!;
    public GetCurrentUserProfileResponse? Profile { get; init; }

    public static GetCurrentUserResponse FromModel(GetCurrentUserResponseModel model) => new()
    {
        Id = model.Id,
        UserName = model.UserName,
        Email = model.Email,
        ActiveRoleCode = model.ActiveRoleCode,
        ActiveRoleName = model.ActiveRoleName,
        Profile = model.Profile is null ? null : GetCurrentUserProfileResponse.FromModel(model.Profile)
    };
}

public class GetCurrentUserProfileResponse
{
    public string? NationalIdNumber { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public DateOnly? BirthDate { get; init; }
    public string? Sex { get; init; }
    public DateTimeOffset? AddressUpdatedAt { get; init; }
    public GetCurrentUserProfileAddressLineResponse? AddressLine { get; init; }

    public static GetCurrentUserProfileResponse FromModel(GetCurrentUserProfileResponseModel model) => new()
    {
        NationalIdNumber = model.NationalIdNumber,
        FirstName = model.FirstName,
        LastName = model.LastName,
        BirthDate = model.BirthDate,
        Sex = model.Sex?.ToString().ToUpperInvariant(),
        AddressUpdatedAt = model.AddressUpdatedAt,
        AddressLine = model.AddressLine is null ? null : GetCurrentUserProfileAddressLineResponse.FromModel(model.AddressLine)
    };
}

public class GetCurrentUserProfileAddressLineResponse
{
    public Guid AddressLineId { get; init; }
    public string AddressLineDetails { get; init; } = null!;
    public Guid WardId { get; init; }
    public string WardName { get; init; } = null!;
    public Guid ProvinceId { get; init; }
    public string ProvinceName { get; init; } = null!;

    public static GetCurrentUserProfileAddressLineResponse FromModel(GetCurrentUserProfileAddressLineResponseModel model) => new()
    {
        AddressLineId = model.AddressLineId,
        AddressLineDetails = model.AddressLineDetails,
        WardId = model.WardId,
        WardName = model.WardName,
        ProvinceId = model.ProvinceId,
        ProvinceName = model.ProvinceName
    };
}
