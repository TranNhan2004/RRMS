using RRMS.Api.Dtos.Common;
using RRMS.Application.Models.Rooms;

namespace RRMS.Api.Dtos.V1.Rooms;

public class GetFilteredRoomsForTenantRequest : FilterRequest<GetFilteredRoomsForTenantResponseItem>
{
    public override FilterQueryMapRequest<GetFilteredRoomsForTenantResponseItem> GetFilterRequestMap() =>
        new FilterQueryMapRequest<GetFilteredRoomsForTenantResponseItem>()
            .Map("id", x => x.Id)
            .Map("name", x => x.Name)
            .Map("description", x => x.Description)
            .Map("charge", x => x.Charge)
            .Map("hasWifi", x => x.HasWifi)
            .Map("hasAirConditioner", x => x.HasAirConditioner)
            .Map("averageRating", x => x.AverageRating)
            .Map("isAvailable", x => x.IsAvailable)
            .Map("landlordFirstName", x => x.LandlordInfo.FirstName)
            .Map("landlordLastName", x => x.LandlordInfo.LastName)
            .Map("provinceName", x => x.AddressLine.ProvinceName)
            .Map("wardName", x => x.AddressLine.WardName)
            .Map("addressLineDetails", x => x.AddressLine.AddressLineDetails);

    public static GetFilteredRoomsForTenantRequestModel ToModel(GetFilteredRoomsForTenantRequest request) => new()
    {
        CurrentPage = request.CurrentPage,
        ItemsPerPage = request.ItemsPerPage,
        SearchGlobalText = request.SearchGlobalText,
        FilterGroup = request.BuildFilterGroup(),
        FilterCriteria = request.BuildFilterCriteria(),
        SortFields = request.BuildSortFields(),
        TimeZoneId = request.ParseTimeZone()
    };
}
