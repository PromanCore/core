using FluentAssertions;
using ProMan.Infrastructure.Services.ActivityLogging;

namespace ProMan.Infrastructure.Tests.Services.ActivityLogging;

public class BackgroundTaskQueueTests
{
    [Fact]
    public async Task QueueAndDequeue_Should_ProcessWorkItemsInOrder()
    {
        var queue = new BackgroundTaskQueue();
        var processedItems = new List<int>();

        await queue.QueueBackgroundWorkItemAsync(_ =>
        {
            processedItems.Add(1);
            return ValueTask.CompletedTask;
        });
        await queue.QueueBackgroundWorkItemAsync(_ =>
        {
            processedItems.Add(2);
            return ValueTask.CompletedTask;
        });

        var firstWorkItem = await queue.DequeueBackgroundWorkItemAsync(CancellationToken.None);
        var secondWorkItem = await queue.DequeueBackgroundWorkItemAsync(CancellationToken.None);

        await firstWorkItem(CancellationToken.None);
        await secondWorkItem(CancellationToken.None);

        processedItems.Should().ContainInOrder(1, 2);
    }
}
