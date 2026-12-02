using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Practice3.Api.Import.RabbitMq;

// One connection for the whole app (a singleton). Opening one is slow: a TCP connection and an AMQP
// handshake. A channel inside it is cheap, so the publisher opens a channel per message instead.
public sealed class RabbitMqConnection(IOptions<QueueOptions> options) : IAsyncDisposable
{
    private readonly SemaphoreSlim _lock = new(1, 1);
    private IConnection? _connection;

    public async Task<IConnection> GetAsync(CancellationToken ct)
    {
        if (_connection is not null)
            return _connection;

        // `lock` can't contain an await; SemaphoreSlim(1, 1) is the async lock. Two requests at the
        // same moment must not open two connections.
        await _lock.WaitAsync(ct);
        try
        {
            if (_connection is null)
            {
                var factory = new ConnectionFactory { HostName = options.Value.HostName, Port = options.Value.Port };
                _connection = await factory.CreateConnectionAsync("practice3-api", ct);
            }
            return _connection;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();
    }
}