using System.Threading.Channels;

namespace Practice3.Api.Import;

/// <summary>A thread-safe in-memory queue: the endpoint writes run ids, the worker reads them.</summary>
public class InMemoryImportQueue : IImportQueue
{
    private readonly Channel<long> _channel = Channel.CreateUnbounded<long>();

    public ValueTask EnqueueAsync(long runId, CancellationToken ct) =>
        _channel.Writer.WriteAsync(runId, ct);

    // Waits (without blocking a thread) until an id arrives; ends when the app stops
    public IAsyncEnumerable<long> ReadAllAsync(CancellationToken ct) =>
        _channel.Reader.ReadAllAsync(ct);
}