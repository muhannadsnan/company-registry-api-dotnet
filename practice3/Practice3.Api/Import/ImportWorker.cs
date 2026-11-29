using System.Diagnostics;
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
            // A new scope per run gives a fresh DbContext and importer, disposed when the run ends.
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var importer = scope.ServiceProvider.GetRequiredService<CompanyImporter>();
            var roleImporter = scope.ServiceProvider.GetRequiredService<RoleImporter>();
            var run = await db.ImportRuns.FindAsync([runId], stoppingToken);
            if (run is null)
                continue;

            // Continue the trace of the POST that queued this run. The request's Activity ended with
            // the 202; this one is its child, so every log line of the run carries the same trace id.
            using var activity = new Activity("ImportRun");
            if (run.TraceParent is not null)
                activity.SetParentId(run.TraceParent);
            activity.Start();

            run.Status = ImportStatus.Running;
            run.StartedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(stoppingToken);
            logger.LogInformation("Import run {RunId} started", runId);

            ImportSummary? summary = null;
            RoleImportSummary? roleSummary = null;
            string? error = null;
            try
            {
                summary = await importer.RunAsync(stoppingToken);
                roleSummary = await roleImporter.RunAsync(stoppingToken);   // roles need the companies first
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A failed import must not kill the worker: record it and wait for the next run.
                logger.LogError(ex, "Import run {RunId} failed", runId);
                error = ex.Message;
            }

            // The importer clears the change tracker after every page, which also forgot `run`.
            // Attach it again, so EF tracks the changes below.
            db.ImportRuns.Attach(run);

            run.Status = error is null ? ImportStatus.Succeeded : ImportStatus.Failed;
            run.Error = error;
            run.Read = summary?.Read ?? 0;
            run.Inserted = summary?.Inserted ?? 0;
            run.Updated = summary?.Updated ?? 0;
            run.Unchanged = summary?.Unchanged ?? 0;
            run.Rejected = summary?.Rejected ?? 0;
            run.RolesSaved = roleSummary?.Saved ?? 0;
            run.FinishedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(CancellationToken.None); // record the result even while stopping

            logger.LogInformation("Import run {RunId} finished: {Status}", runId, run.Status);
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