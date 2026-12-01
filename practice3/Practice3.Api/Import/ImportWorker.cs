using Microsoft.EntityFrameworkCore;
using Practice3.Api.Data;

namespace Practice3.Api.Import;

public class ImportWorker(
    InMemoryImportQueue queue,
    IServiceScopeFactory scopeFactory,
    ILogger<ImportWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await MarkUnfinishedRunsAbandonedAsync(stoppingToken);

        await foreach (var runId in queue.ReadAllAsync(stoppingToken))
        {
            // The worker is a singleton that lives as long as the app; a DbContext should live short.
            // A new scope per run gives a fresh processor, DbContext and importers, disposed when the run ends.
            await using var scope = scopeFactory.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<ImportRunProcessor>().ProcessAsync(runId, stoppingToken);
        }
    }

    // The queue lives in memory, so a restart empties it. Runs that were Queued or Running when the
    // app stopped will never finish; mark them, or the 409 check would block every new import.
    private async Task MarkUnfinishedRunsAbandonedAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // One UPDATE … WHERE in SQL; no rows are loaded.
        var count = await db.ImportRuns
            .Where(r => ImportRun.ActiveStatuses.Contains(r.Status))
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, ImportStatus.Abandoned)
                .SetProperty(r => r.FinishedAt, DateTimeOffset.UtcNow), ct);

        if (count > 0)
            logger.LogWarning("Marked {Count} unfinished import run(s) as Abandoned", count);
    }
}