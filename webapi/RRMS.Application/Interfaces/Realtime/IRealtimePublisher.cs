namespace RRMS.Application.Interfaces.Realtime;

public interface IRealtimePublisher
{
    Task PublishToUserAsync<T>(Guid userId, string eventName, T payload, CancellationToken cancellationToken = default);
    Task PublishToUsersAsync<T>(IReadOnlyCollection<Guid> userIds, string eventName, T payload, CancellationToken cancellationToken = default);
}
