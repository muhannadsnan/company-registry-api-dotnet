using System.ComponentModel.DataAnnotations;

namespace Practice3.Api.Contracts;

// The version goes out with the note, and comes back with the next save.
public record CompanyNoteDto(string? Note, uint Version);

public record UpdateNoteRequest([property: MaxLength(2000)] string? Note, uint Version);
