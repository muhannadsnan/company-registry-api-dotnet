using System.ComponentModel.DataAnnotations;

namespace Practice3.Api.Contracts;

public record CompanySearchQuery(string? Name, string? OrgForm,
    [property: Range(1, 1000)] int Page = 1,
    [property: Range(1, 100)] int PageSize = 20);