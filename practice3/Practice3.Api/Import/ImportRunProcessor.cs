using System.Diagnostics;
using Practice3.Api.Data;

namespace Practice3.Api.Import;

// Runs one queued import from start to finish. Scoped: a new one (with its own DbContext) per run.
// The in-memory worker calls it; the RabbitMQ consumer (step 11c) will call the same method.
public class ImportRunProcessor(
    AppDbContext db,
    CompanyImporter importer,
    RoleImporter roleImporter,
    ILogger<ImportRunProcessor> logger)
{
    public async Task ProcessAsync(long runId, CancellationToken ct)
    {
        var run = await db.ImportRuns.FindAsync([runId], ct);
        if (run is null)
            return;

        // Continue the trace of the POST that queued this run. The request's Activity ended with
        // the 202; this one is its child, so every log line of the run carries the same trace id.
        using var activity = new Activity("ImportRun");
        if (run.TraceParent is not null)
            activity.SetParentId(run.TraceParent);
        activity.Start();

        run.Status = ImportStatus.Running;
        run.StartedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Import run {RunId} started", runId);

        ImportSummary? summary = null;
        RoleImportSummary? roleSummary = null;
        string? error = null;
        try
        {
            summary = await importer.RunAsync(ct);
            roleSummary = await roleImporter.RunAsync(ct);   // roles need the companies first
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
