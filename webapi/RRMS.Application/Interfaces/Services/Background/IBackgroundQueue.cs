namespace RRMS.Application.Interfaces.Services.Background;

public interface IBackgroundQueue<TJob>
{
    ValueTask<Guid> EnqueueAsync(TJob payload, CancellationToken cancellationToken = default);
}
