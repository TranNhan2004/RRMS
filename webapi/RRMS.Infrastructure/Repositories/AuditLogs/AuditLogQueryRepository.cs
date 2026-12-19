using RRMS.Application.Interfaces.Repositories.AuditLogs;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.AuditLogs;

public class AuditLogQueryRepository : GenericQueryRepository<AuditLog>, IAuditLogQueryRepository
{
    public AuditLogQueryRepository(Serilog.ILogger logger, RRMSQueryDbContext appDbContext)
        : base(logger, appDbContext)
    {
    }
}
