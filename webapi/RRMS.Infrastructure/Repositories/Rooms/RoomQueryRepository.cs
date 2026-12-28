using RRMS.Application.Interfaces.Repositories.Rooms;
using RRMS.Application.Models.Addresses;
using RRMS.Application.Models.Common;
using RRMS.Application.Models.Rooms;
using RRMS.Application.Models.Users;
using RRMS.Domain.Entities;
using RRMS.Domain.Enums.Rooms;
using RRMS.Infrastructure.Persistence;
using RRMS.Infrastructure.Persistence.Extensions;

namespace RRMS.Infrastructure.Repositories.Rooms;

public class RoomQueryRepository : GenericQueryRepository<Room>, IRoomQueryRepository
{
    public RoomQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext context) : base(logger, context)
    {
    }

    public async Task<FilterResult<GetFilteredRoomsForTenantResponseItemModel>> FindFilteredRoomsForTenantAsync(
        GetFilteredRoomsForTenantRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.UtcDateTime);
        var query = from room in _dbContext.Set<Room>()
                    join address in _dbContext.Set<AddressLine>()
                        on room.AddressLineId equals address.Id
                    join ward in _dbContext.Set<Ward>()
                        on address.WardId equals ward.Id
                    join province in _dbContext.Set<Province>()
                        on ward.ProvinceId equals province.Id
                    join user in _dbContext.Set<User>()
                        on room.LandlordId equals user.Id
                    join profile in _dbContext.Set<UserProfile>()
                        on user.Id equals profile.UserId into profiles
                    from profile in profiles.DefaultIfEmpty()
                    let charge = (from item in _dbContext.Set<RoomCharge>()
                                  where item.RoomId == room.Id
                                    && item.StartDate <= today
                                    && (item.EndDate == null || item.EndDate >= today)
                                  orderby item.StartDate descending, item.Id
                                  select (decimal?)item.Charge).FirstOrDefault()
                    where charge != null
                    select new GetFilteredRoomsForTenantResponseItemModel
                    {
                        Id = room.Id,
                        Name = room.Name,
                        Description = room.Description,
                        Charge = charge.Value,
                        HasWifi = room.HasWifi,
                        HasAirConditioner = room.HasAirConditioner,
                        AverageRating = room.AverageRating,
                        IsAvailable = _dbContext.Set<RoomCode>()
                            .Any(code => code.RoomId == room.Id
                                && code.Status != RoomCodeStatus.Full
                                && code.Status != RoomCodeStatus.Unliveable),
                        AddressLine = new GetAddressLineDetailsResponseModel
                        {
                            AddressLineId = address.Id,
                            AddressLineDetails = address.Details,
                            WardId = ward.Id,
                            WardName = ward.Name,
                            ProvinceId = province.Id,
                            ProvinceName = province.Name
                        },
                        LandlordInfo = new GetLandlordInfoResponseModel
                        {
                            FirstName = profile == null ? null : profile.FirstName,
                            LastName = profile == null ? null : profile.LastName
                        },
                        DefaultImage = (from image in _dbContext.Set<RoomImage>()
                                        where image.RoomId == room.Id && image.IsDefault
                                        orderby image.OrderNumber, image.Id
                                        select new GetRoomImageResponseModel
                                        {
                                            Id = image.Id,
                                            Description = image.Description,
                                            IsDefault = image.IsDefault,
                                            OrderNumber = image.OrderNumber
                                        }).FirstOrDefault()
                    };

        if (!request.SortFields.Any(field => string.Equals(field.FieldName, "id", StringComparison.OrdinalIgnoreCase)))
        {
            request.SortFields.Add(new SortField
            {
                FieldName = "id",
                IsAscending = true
            });
        }

        return await query.ToFilterResultAsync(request, cancellationToken);
    }
}
