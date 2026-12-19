using RRMS.Application.Interfaces.Repositories.UserRoles;
using Microsoft.EntityFrameworkCore;
using RRMS.Application.Models.Authentication;
using RRMS.Domain.Entities;
using RRMS.Domain.Enums.Users;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.UserRoles;

public class UserRoleQueryRepository : GenericQueryRepository<UserRole>, IUserRoleQueryRepository
{
    public UserRoleQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext appDbContext)
        : base(logger, appDbContext)
    {
    }

    public async Task<IReadOnlyList<GetEligibleRoleResponseModel>> FindEligibleRoleDetailsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var query = from userRole in _dbContext.Set<UserRole>()
                    join user in _dbContext.Set<User>() on userRole.UserId equals user.Id
                    join role in _dbContext.Set<Role>() on userRole.RoleId equals role.Id
                    where user.Id == userId && user.IsEmailVerified && user.Status == UserStatus.Active
                    select new { role.Code, role.DisplayName };

        var roles = await query.Distinct().OrderBy(role => role.Code).ToListAsync(cancellationToken);
        return roles.Select(role => new GetEligibleRoleResponseModel
        {
            Code = role.Code,
            DisplayName = role.DisplayName
        }).ToList();
    }

    public async Task<IReadOnlyList<string>> FindEligibleRoleCodesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var query = from userRole in _dbContext.Set<UserRole>()
                    join user in _dbContext.Set<User>() on userRole.UserId equals user.Id
                    join role in _dbContext.Set<Role>() on userRole.RoleId equals role.Id
                    where user.Id == userId && user.IsEmailVerified && user.Status == UserStatus.Active
                    orderby role.Code
                    select role.Code;
        return await query.Distinct().ToListAsync(cancellationToken);
    }
}
