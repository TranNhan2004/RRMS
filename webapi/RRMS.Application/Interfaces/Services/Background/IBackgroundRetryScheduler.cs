using RRMS.Application.Models.Background;

namespace RRMS.Application.Interfaces.Services.Background;

public interface IBackgroundRetryScheduler
{
    bool TrySchedule<TJob>(BackgroundJob<TJob> job, TimeSpan delay);
}
