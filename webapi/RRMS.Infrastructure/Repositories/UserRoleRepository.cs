using Microsoft.EntityFrameworkCore;
using RRMS.Application.Interfaces.Repositories;
using RRMS.Application.Models.Authentication;
using RRMS.Domain.Entities;
using RRMS.Domain.Enums.Users;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories;

public class UserRoleRepository : GenericRepository<UserRole>, IUserRoleRepository
{
    public UserRoleRepository(Serilog.ILogger logger, AppDbContext appDbContext)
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

        var roles = await query.Distinct().OrderBy(role => role.Code).AsNoTracking().ToListAsync(cancellationToken);
        return roles.Select(role => new GetEligibleRoleResponseModel
        {
            Code = role.Code,
            DisplayName = role.DisplayName
        }).ToList();
    }

    public async Task<IReadOnlyList<string>> FindEligibleRoleCodesAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var query = from userRole in _dbContext.Set<UserRole>().AsNoTracking()
                    join user in _dbContext.Set<User>().AsNoTracking() on userRole.UserId equals user.Id
                    join role in _dbContext.Set<Role>().AsNoTracking() on userRole.RoleId equals role.Id
                    where user.Id == userId && user.IsEmailVerified && user.Status == UserStatus.Active
                    orderby role.Code
                    select role.Code;
        return await query.Distinct().ToListAsync(cancellationToken);
    }
}
