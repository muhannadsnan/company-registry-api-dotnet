namespace Practice3.Api.Data;

public class User
{
    public long Id { get; set; }

    // Stored lower-case; login lower-cases the input too, so "Admin" and "admin" are the same user.
    public required string Username { get; set; }

    // PBKDF2 from PasswordHasher: the salt and iteration count are inside the string.
    public required string PasswordHash { get; set; }

    // Space-separated, the way OAuth writes them: "companies.read companies.import"
    public required string Scopes { get; set; }
}