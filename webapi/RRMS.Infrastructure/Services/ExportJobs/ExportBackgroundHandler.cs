using RRMS.Application.Exceptions.Background;
using RRMS.Application.Interfaces.Services.Background;
using RRMS.Application.Interfaces.Services.Exports;
using RRMS.Application.Models.Exports;

namespace RRMS.Infrastructure.Services.ExportJobs;

internal sealed class ExportBackgroundHandler : IBackgroundHandler<ExportJobModel>
{
    private readonly IEnumerable<IExportJobHandler> _handlers;
    private readonly Serilog.ILogger _logger;

    public ExportBackgroundHandler(IEnumerable<IExportJobHandler> handlers, Serilog.ILogger logger)
    {
        _handlers = handlers;
        _logger = logger;
    }

    public async Task HandleAsync(ExportJobModel job, CancellationToken cancellationToken)
    {
        var handlers = _handlers.Where(handler => handler.CanHandle(job)).Take(2).ToList();
        if (handlers.Count != 1)
        {
            throw new NonRetryableBackgroundException("An export job must have exactly one matching handler.");
        }

        var result = await handlers[0].HandleAsync(job, cancellationToken);
        _logger.Information("Export job {ExportJobId} completed with file {FileId}", job.JobId, result.FileId);
    }
}
