using System.Text;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Practice3.Api.Import.RabbitMq;

// The RabbitMQ version of ImportWorker: RabbitMQ pushes run ids here, one at a time. A message is
// acked (deleted) only after its run has finished, so a run cut short by a restart is delivered again.
public sealed class RabbitMqImportConsumer(
    RabbitMqConnection rabbit,
    IOptions<QueueOptions> options,
    IServiceScopeFactory scopeFactory,
    ILogger<RabbitMqImportConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // RabbitMQ may be down when the app starts: retry, instead of stopping the whole API.
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("RabbitMQ is not reachable ({Reason}); retrying in 5 s", ex.Message);
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        var queueName = options.Value.QueueName;
        var connection = await rabbit.GetAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        // The same declaration as the publisher: whichever runs first creates the queue.
        await channel.QueueDeclareAsync(queueName, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: stoppingToken);

        // Prefetch 1: RabbitMQ sends the next message only after this one is acked. One import at a time.
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, message) =>
        {
            try
            {
                var runId = long.Parse(Encoding.UTF8.GetString(message.Body.Span));
                if (message.Redelivered)
                    logger.LogWarning("Import run {RunId} delivered again: it didn't finish last time", runId);

                await using (var scope = scopeFactory.CreateAsyncScope())
                {
                    await scope.ServiceProvider.GetRequiredService<ImportRunProcessor>()
                        .ProcessAsync(runId, stoppingToken);
                }

                // Done: now RabbitMQ deletes the message.
                await channel.BasicAckAsync(message.DeliveryTag, multiple: false);
            }
            catch (OperationCanceledException)
            {
                // The app is stopping mid-run: no ack. RabbitMQ keeps the message and delivers it again.
            }
            catch (Exception ex)
            {
                // A message we can't process (a broken body, the database down): drop it rather than
                // retry it forever. (In production, a dead-letter queue would keep it for someone to look at.)
                logger.LogError(ex, "Could not process an import message; dropping it");
                await channel.BasicNackAsync(message.DeliveryTag, multiple: false, requeue: false);
            }
        };

        // autoAck: false = we ack ourselves, after the work, not when the message arrives.
        await channel.BasicConsumeAsync(queueName, autoAck: false, consumer, stoppingToken);
        logger.LogInformation("Waiting for import runs on RabbitMQ queue {Queue}", queueName);

        // RabbitMQ calls the handler above for each message; keep the channel open until the app stops.
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}