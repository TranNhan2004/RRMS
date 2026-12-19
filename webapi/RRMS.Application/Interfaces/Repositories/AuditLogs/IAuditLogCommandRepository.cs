using RRMS.Domain.Entities;

namespace RRMS.Application.Interfaces.Repositories.AuditLogs;

public interface IAuditLogCommandRepository : IGenericCommandRepository<AuditLog>
{
}
