using System.Threading.Channels;

namespace EngineeringLab.Core.Concurrency;

public static class BoundedWork
{
    public static async Task RunAsync<T>(
        IEnumerable<T> items,
        int capacity,
        int workers,
        Func<T, CancellationToken, ValueTask> handle,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(handle);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(workers);

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Channel<T> channel = Channel.CreateBounded<T>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleWriter = true,
            SingleReader = workers == 1
        });

        Task[] tasks = new Task[workers + 1];
        for (int worker = 0; worker < workers; worker++)
        {
            tasks[worker] = ConsumeAsync();
        }

        tasks[^1] = ProduceAsync();
        await Task.WhenAll(tasks);
        cancellationToken.ThrowIfCancellationRequested();

        async Task ProduceAsync()
        {
            try
            {
                stop.Token.ThrowIfCancellationRequested();
                foreach (T item in items)
                {
                    stop.Token.ThrowIfCancellationRequested();
                    await channel.Writer.WriteAsync(item, stop.Token);
                }
            }
            catch
            {
                await stop.CancelAsync();
                throw;
            }
            finally
            {
                channel.Writer.TryComplete();
            }
        }

        async Task ConsumeAsync()
        {
            try
            {
                await foreach (T item in channel.Reader.ReadAllAsync(stop.Token))
                {
                    stop.Token.ThrowIfCancellationRequested();
                    await handle(item, stop.Token);
                }
            }
            catch
            {
                await stop.CancelAsync();
                throw;
            }
        }
    }
}
