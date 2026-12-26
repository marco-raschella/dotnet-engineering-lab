using System.Collections.Concurrent;
using EngineeringLab.Core.Concurrency;

namespace EngineeringLab.UnitTests;

public class BoundedWorkTests
{
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task Full_queue_bounds_producer_lookahead_and_drains_every_item()
    {
        var producerReachedPendingWrite = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseWorkers = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellation = new CancellationTokenSource(Deadline);
        var processed = new ConcurrentBag<int>();
        int enumerated = 0;

        Task run = BoundedWork.RunAsync(Items(), capacity: 3, workers: 2, async (item, token) =>
        {
            await releaseWorkers.Task.WaitAsync(token);
            processed.Add(item);
        }, cancellation.Token);

        await producerReachedPendingWrite.Task.WaitAsync(cancellation.Token);
        Assert.Equal(6, Volatile.Read(ref enumerated)); // Two active, three buffered, one pending.
        releaseWorkers.SetResult();
        await run.WaitAsync(cancellation.Token);

        Assert.Equal(Enumerable.Range(1, 12), processed.Order());

        IEnumerable<int> Items()
        {
            for (int item = 1; item <= 12; item++)
            {
                Volatile.Write(ref enumerated, item);
                if (item == 6)
                {
                    producerReachedPendingWrite.SetResult();
                }

                yield return item;
            }
        }
    }

    [Fact]
    public async Task Handler_failure_unblocks_the_producer_and_preserves_the_error()
    {
        var fail = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellation = new CancellationTokenSource(Deadline);
        Task run = BoundedWork.RunAsync(Enumerable.Range(0, 100), 1, 1, async (_, token) =>
        {
            await fail.Task.WaitAsync(token);
            throw new InvalidOperationException("cannot process");
        }, cancellation.Token);

        fail.SetResult();
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => run.WaitAsync(Deadline));
        Assert.Equal("cannot process", error.Message);
    }

    [Fact]
    public async Task Cancellation_stops_a_worker_and_a_producer_that_have_pending_work()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellation = new CancellationTokenSource(Deadline);
        Task run = BoundedWork.RunAsync(Enumerable.Range(0, 100), 1, 1, async (_, token) =>
        {
            started.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
        }, cancellation.Token);

        await started.Task.WaitAsync(Deadline);
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(Deadline));
    }

    [Fact]
    public async Task Producer_failure_is_observable()
    {
        using var cancellation = new CancellationTokenSource(Deadline);
        var error = await Assert.ThrowsAsync<FormatException>(() => BoundedWork.RunAsync(
            BrokenInput(), 1, 2, (_, _) => ValueTask.CompletedTask, cancellation.Token));
        Assert.Equal("corrupt input", error.Message);

        static IEnumerable<int> BrokenInput()
        {
            yield return 1;
            throw new FormatException("corrupt input");
        }
    }
}
