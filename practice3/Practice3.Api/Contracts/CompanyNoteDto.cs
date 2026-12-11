using System.ComponentModel.DataAnnotations;

namespace Practice3.Api.Contracts;

public record CompanyNoteDto(string? Note);

public record UpdateNoteRequest([property: MaxLength(2000)] string? Note);
