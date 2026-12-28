using RRMS.Application.Interfaces.Repositories.Users;
using Microsoft.EntityFrameworkCore;
using RRMS.Application.Models.Users;
using RRMS.Application.Models.Common;
using RRMS.Infrastructure.Persistence.Extensions;
using RRMS.Domain.Entities;
using RRMS.Domain.Enums.Users;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.Users;

public class UserQueryRepository : GenericQueryRepository<User>, IUserQueryRepository
{
    public UserQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext context) : base(logger, context)
    {
    }

    public async Task<FilterResult<GetFilteredUserResponseItemModel>> FindFilteredUsersAsync(
        GetFilteredUsersRequestModel request,
        CancellationToken cancellationToken = default)
    {
        var query = from user in _dbContext.Set<User>()
                    join profile in _dbContext.Set<UserProfile>()
                        on user.Id equals profile.UserId into profiles
                    from profile in profiles.DefaultIfEmpty()
                    select new GetFilteredUserResponseItemModel
                    {
                        Id = user.Id,
                        UserName = user.UserName,
                        Email = user.Email,
                        FirstName = profile == null ? null : profile.FirstName,
                        LastName = profile == null ? null : profile.LastName,
                        Status = user.Status,
                        Roles = (from userRole in _dbContext.Set<UserRole>()
                                 join role in _dbContext.Set<Role>() on userRole.RoleId equals role.Id
                                 where userRole.UserId == user.Id
                                 orderby role.OrderNumber, role.Id
                                 select new GetFilteredUserRoleResponseModel
                                 {
                                     Code = role.Code,
                                     DisplayName = role.DisplayName
                                 }).ToList(),
                        Sex = profile == null ? null : profile.Sex,
                        BirthDate = profile == null ? null : profile.BirthDate
                    };

        if (request.SortFields.Count == 0)
        {
            request.SortFields.Add(new SortField
            {
                FieldName = "userName",
                IsAscending = true
            });
        }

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

    public Task<int> FindActiveUserCountAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default) =>
        _dbContext.Set<User>().CountAsync(user => userIds.Contains(user.Id) && user.Status == UserStatus.Active, cancellationToken);

    public Task<bool> FindEmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
        _dbContext.Set<User>().IgnoreQueryFilters().AnyAsync(user => user.Email.ToLower() == email, cancellationToken);

    public Task<GetCurrentUserResponseModel?> FindCurrentUserAsync(
        Guid userId,
        string activeRoleCode,
        CancellationToken cancellationToken = default)
    {
        var query = from user in _dbContext.Set<User>()
                    join profile in _dbContext.Set<UserProfile>()
                        on user.Id equals profile.UserId into profiles
                    from profile in profiles.DefaultIfEmpty()

                    join addressLine in _dbContext.Set<AddressLine>()
                        on profile.AddressLineId equals addressLine.Id into addressLines
                    from addressLine in addressLines.DefaultIfEmpty()
                    join ward in _dbContext.Set<Ward>()
                        on addressLine.WardId equals ward.Id into wards
                    from ward in wards.DefaultIfEmpty()
                    join province in _dbContext.Set<Province>()
                        on ward.ProvinceId equals province.Id into provinces
                    from province in provinces.DefaultIfEmpty()

                    join userRole in _dbContext.Set<UserRole>()
                        on user.Id equals userRole.UserId into userRoles
                    from userRole in userRoles.DefaultIfEmpty()
                    join role in _dbContext.Set<Role>()
                        on userRole.RoleId equals role.Id into roles
                    from role in roles.DefaultIfEmpty()
                    where user.Id == userId && role.Code.ToLower() == activeRoleCode.ToLower()
                    select new GetCurrentUserResponseModel
                    {
                        Id = user.Id,
                        UserName = user.UserName,
                        Email = user.Email,
                        ActiveRoleCode = role.Code,
                        ActiveRoleName = role.DisplayName,
                        Profile = profile == null ? null : new()
                        {
                            NationalIdNumber = profile.NationalIdNumber,
                            FirstName = profile.FirstName,
                            LastName = profile.LastName,
                            BirthDate = profile.BirthDate,
                            Sex = profile.Sex,
                            AddressUpdatedAt = profile.AddressUpdatedAt,
                            AddressLine = addressLine == null ? null : new()
                            {
                                AddressLineId = addressLine.Id,
                                AddressLineDetails = addressLine.Details,
                                WardId = ward.Id,
                                WardName = ward.Name,
                                ProvinceId = province.Id,
                                ProvinceName = province.Name
                            }
                        }
                    };

        return query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<LocalBypassUserResponseModel?> FindLocalBypassUserAsync(
        string email,
        string activeRoleCode,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var query = from user in _dbContext.Set<User>()
                    join userRole in _dbContext.Set<UserRole>() on user.Id equals userRole.UserId
                    join role in _dbContext.Set<Role>() on userRole.RoleId equals role.Id
                    where user.Email.ToLower() == normalizedEmail
                    select new
                    {
                        user.Id,
                        user.UserName,
                        user.Email,
                        RoleCode = role.Code
                    };

        var rows = await query.ToListAsync(cancellationToken);
        var activeRole = rows.FirstOrDefault(row =>
            string.Equals(row.RoleCode, activeRoleCode.Trim(), StringComparison.OrdinalIgnoreCase));

        if (activeRole is null)
        {
            return null;
        }

        return new LocalBypassUserResponseModel
        {
            Id = activeRole.Id,
            UserName = activeRole.UserName,
            Email = activeRole.Email,
            ActiveRole = activeRole.RoleCode,
            Roles = [.. rows.Select(row => row.RoleCode).Distinct(StringComparer.Ordinal)]
        };
    }
}
