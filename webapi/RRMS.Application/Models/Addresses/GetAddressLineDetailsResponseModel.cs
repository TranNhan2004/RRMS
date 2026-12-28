namespace RRMS.Application.Models.Addresses;

public class GetAddressLineDetailsResponseModel
{
    public Guid AddressLineId { get; init; }
    public string AddressLineDetails { get; init; } = null!;
    public Guid WardId { get; set; }
    public string WardName { get; set; } = null!;
    public Guid ProvinceId { get; set; }
    public string ProvinceName { get; set; } = null!;
}