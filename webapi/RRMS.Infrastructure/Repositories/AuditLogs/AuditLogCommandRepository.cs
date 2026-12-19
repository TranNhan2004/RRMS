using RRMS.Application.Interfaces.Repositories.AuditLogs;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Repositories.AuditLogs;

public class AuditLogCommandRepository : GenericCommandRepository<AuditLog>, IAuditLogCommandRepository
{
    public AuditLogCommandRepository(Serilog.ILogger logger, RRMSCommandDbContext context) : base(logger, context)
    {
    }
}
