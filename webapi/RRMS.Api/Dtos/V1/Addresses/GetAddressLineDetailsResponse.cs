using RRMS.Application.Models.Addresses;

namespace RRMS.Api.Dtos.V1.Addresses;

public class GetAddressLineDetailsResponse
{
    public Guid AddressLineId { get; init; }
    public string AddressLineDetails { get; init; } = null!;
    public Guid WardId { get; init; }
    public string WardName { get; init; } = null!;
    public Guid ProvinceId { get; init; }
    public string ProvinceName { get; init; } = null!;

    public static GetAddressLineDetailsResponse FromModel(GetAddressLineDetailsResponseModel model) => new()
    {
        AddressLineId = model.AddressLineId,
        AddressLineDetails = model.AddressLineDetails,
        WardId = model.WardId,
        WardName = model.WardName,
        ProvinceId = model.ProvinceId,
        ProvinceName = model.ProvinceName
    };
}