using RRMS.Application.Models.Background;

namespace RRMS.Application.Interfaces.Services.Background;

public interface IBackgroundHandler<TJob>
{
    Task HandleAsync(TJob job, CancellationToken cancellationToken);

    Task OnFailedAsync(TJob job, BackgroundFailure failure, CancellationToken cancellationToken)
        => Task.CompletedTask;
}
