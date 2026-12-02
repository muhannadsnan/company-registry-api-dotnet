using System.Text;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace Practice3.Api.Import.RabbitMq;

// Publishes a run id to a durable RabbitMQ queue, so a queued import survives a restart of the app.
public sealed class RabbitMqImportQueue(RabbitMqConnection rabbit, IOptions<QueueOptions> options) : IImportQueue
{
    public async ValueTask EnqueueAsync(long runId, CancellationToken ct)
    {
        var queueName = options.Value.QueueName;
        var connection = await rabbit.GetAsync(ct);

        // Publisher confirms: BasicPublishAsync waits until RabbitMQ has the message, so the 202
        // is only sent once the job is safe. A channel per message: cheap, and not shared between threads.
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            ct);

        // Creates the queue if it's missing; does nothing if it already exists with the same settings.
        // durable: the queue itself survives a RabbitMQ restart.
        await channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: ct);

        var body = Encoding.UTF8.GetBytes(runId.ToString());
        var properties = new BasicProperties { Persistent = true }; // the message is written to disk too
        await channel.BasicPublishAsync(exchange: "", routingKey: queueName, mandatory: false,
            basicProperties: properties, body: body, cancellationToken: ct);
    }
}