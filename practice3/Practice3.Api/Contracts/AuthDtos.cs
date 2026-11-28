using System.ComponentModel.DataAnnotations;

namespace Practice3.Api.Contracts;

public record LoginRequest([property: Required] string Username, [property: Required] string Password);

// The scopes and expiry next to the token, so a frontend doesn't have to decode it.
public record LoginResponse(string Token, DateTimeOffset ExpiresAt, string Username, string[] Scopes);