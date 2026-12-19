using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RRMS.Application.Interfaces.Services.Background;
using RRMS.Application.Models.Audit;
using RRMS.Domain.Entities;
using RRMS.Infrastructure.Persistence;

namespace RRMS.Infrastructure.Services.Audit;

internal sealed class AuditLogHandler : IBackgroundHandler<AuditLogJob>
{
    private readonly RRMSCommandDbContext _context;

    public AuditLogHandler(RRMSCommandDbContext context)
    {
        _context = context;
    }

    public async Task HandleAsync(AuditLogJob job, CancellationToken cancellationToken)
    {
        var logs = JsonSerializer.Deserialize<List<AuditLog>>(job.SerializedLogs)
            ?? throw new InvalidOperationException("Audit job has no entries.");

        var ids = logs.Select(log => log.Id).ToArray();

        var existing = await _context.AuditLogs
            .Where(log => ids.Contains(log.Id))
            .Select(log => log.Id)
            .ToListAsync(cancellationToken);

        _context.AuditLogs.AddRange(logs.Where(log => !existing.Contains(log.Id)));
        await _context.SaveChangesWithoutAuditAsync(cancellationToken);
    }
}
