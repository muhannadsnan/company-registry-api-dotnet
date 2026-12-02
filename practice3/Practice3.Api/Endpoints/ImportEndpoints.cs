using System.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Practice3.Api.Auth;
using Practice3.Api.Contracts;
using Practice3.Api.Data;
using Practice3.Api.Import;

namespace Practice3.Api.Endpoints;

public static class ImportEndpoints
{
    public static void Map(WebApplication app)
    {
        var group = app.MapGroup("/api/imports").RequireAuthorization(Scopes.Import);

        group.MapPost("/", Start)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        group.MapGet("/{id:long}", GetById);
        group.MapGet("/", List);
    }

    // 202 Accepted: "I've taken the job, it isn't done yet; follow the Location header for its status."
    private static async Task<Results<Accepted<ImportRunDto>, ProblemHttpResult>> Start(
        AppDbContext db, IImportQueue queue, CancellationToken ct)
    {
        var active = await db.ImportRuns.AnyAsync(r => ImportRun.ActiveStatuses.Contains(r.Status), ct);
        if (active)
            return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict,
                title: "An import is already queued or running");

        var run = new ImportRun
        {
            Status = ImportStatus.Queued,
            QueuedAt = DateTimeOffset.UtcNow,
            TraceParent = Activity.Current?.Id, // this request's traceparent, for the worker
        };
        db.ImportRuns.Add(run);
        await db.SaveChangesAsync(ct);

        // Two writes, the database and the queue, with no transaction across them. If the queue is down,
        // the run would stay Queued forever and every new POST would get a 409. So mark it Failed.
        try
        {
            await queue.EnqueueAsync(run.Id, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            run.Status = ImportStatus.Failed;
            run.Error = $"Could not queue the run: {ex.Message}";
            run.FinishedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(CancellationToken.None);
            return TypedResults.Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                title: "The import queue is not available; try again later");
        }

        return TypedResults.Accepted($"/api/imports/{run.Id}", ImportRunDto.From(run));
    }

    private static async Task<Results<Ok<ImportRunDto>, NotFound>> GetById(
        long id, AppDbContext db, CancellationToken ct)
    {
        var run = await db.ImportRuns.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);
        return run is null ? TypedResults.NotFound() : TypedResults.Ok(ImportRunDto.From(run));
    }

    private static async Task<Ok<List<ImportRunDto>>> List(AppDbContext db, CancellationToken ct)
    {
        var runs = await db.ImportRuns.AsNoTracking().OrderByDescending(r => r.Id).Take(20).ToListAsync(ct);
        return TypedResults.Ok(runs.Select(ImportRunDto.From).ToList());
    }
}