using System.ComponentModel.DataAnnotations;

namespace Practice3.Api.Contracts;

// Name is required (non-nullable) and at least 2 letters, so a search can't list every person.
public record PersonSearchQuery(
    [property: MinLength(2)] string Name,
    [property: Range(1, 1000)] int Page = 1,
    [property: Range(1, 100)] int PageSize = 20);