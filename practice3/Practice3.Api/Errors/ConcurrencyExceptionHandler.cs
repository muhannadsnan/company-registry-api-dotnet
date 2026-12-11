using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace Practice3.Api.Errors;

// UseExceptionHandler asks each registered IExceptionHandler in turn. This one handles a single exception
// type and returns false for the rest, which end as the ProblemDetails 500 from step 15.
public class ConcurrencyExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not DbUpdateConcurrencyException)
            return false;

        context.Response.StatusCode = StatusCodes.Status409Conflict;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails =
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Someone else saved this first",
                Detail = "Read it again to get the current version, then save again.",
            },
        });
    }
}
