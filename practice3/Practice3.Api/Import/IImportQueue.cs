namespace Practice3.Api.Import;

public interface IImportQueue
{
    /// <summary>Where a queued run id goes. In memory now; RabbitMQ in step 11.</summary>
    ValueTask EnqueueAsync(long runId, CancellationToken ct);
}