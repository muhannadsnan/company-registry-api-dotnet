namespace Practice3.Api.Data;

public enum ImportStatus
{
    Queued,
    Running,
    Succeeded,
    Failed,
    Abandoned,
}

/// <summary>One row per import: its status, when it ran, and what happened to the rows.</summary>
public class ImportRun
{
    // An import is "active" while it waits or runs. One list, used by the 409 check and by the worker.
    public static readonly ImportStatus[] ActiveStatuses = [ImportStatus.Queued, ImportStatus.Running];

    public long Id { get; set; }
    public ImportStatus Status { get; set; }
    public DateTimeOffset QueuedAt { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }

    public int Read { get; set; }
    public int Inserted { get; set; }
    public int Updated { get; set; }
    public int Unchanged { get; set; }
    public int Rejected { get; set; }
    public string? Error { get; set; }

    public int RolesSaved { get; set; }

    // The W3C traceparent of the POST that queued the run: the worker continues that trace.
    public string? TraceParent { get; set; }
}