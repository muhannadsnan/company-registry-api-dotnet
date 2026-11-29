using Practice3.Api.Data;

namespace Practice3.Api.Contracts;

public record ImportRunDto(long Id, string Status, DateTimeOffset QueuedAt, DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt, int Read, int Inserted, int Updated, int Unchanged, int Rejected, int RolesSaved, string? Error, string? TraceId)
{
    public static ImportRunDto From(ImportRun r) => new(r.Id, r.Status.ToString(), r.QueuedAt, r.StartedAt,
        r.FinishedAt, r.Read, r.Inserted, r.Updated, r.Unchanged, r.Rejected, r.RolesSaved, r.Error, r.TraceParent?.Split('-')[1]);
}