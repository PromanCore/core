namespace ProMan.Application.Common.Interfaces;

public interface IBackgroundTaskQueue
{
    ValueTask QueueBackgroundWorkItemAsync(Func<CancellationToken, ValueTask> workItem);
    ValueTask<Func<CancellationToken, ValueTask>> DequeueBackgroundWorkItemAsync(CancellationToken cancellationToken);
}
