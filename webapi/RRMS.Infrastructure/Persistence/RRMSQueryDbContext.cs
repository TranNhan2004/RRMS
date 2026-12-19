using Microsoft.EntityFrameworkCore;

namespace RRMS.Infrastructure.Persistence;

public class RRMSQueryDbContext : RRMSDbContext
{
    public RRMSQueryDbContext(DbContextOptions<RRMSQueryDbContext> options) : base(options)
    {
        ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
    }
}
