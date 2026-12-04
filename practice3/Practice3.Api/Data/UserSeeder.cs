using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Practice3.Api.Auth;

namespace Practice3.Api.Data;

// Creates the deployed site's users on startup, so a fresh database has someone to log in as.
// Each password comes from the configuration (environment variables on Render), never from git.
// A user without a password in the configuration is skipped; an existing user is left alone.
public static class UserSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<User> hasher, IConfiguration config)
    {
        // The frontend logs in as demo-reader, so its password is public on purpose: it can only read.
        await AddIfMissingAsync("demo-reader", config["Seed:ReaderPassword"], Scopes.Read);
        await AddIfMissingAsync("admin", config["Seed:AdminPassword"], $"{Scopes.Read} {Scopes.Import}");
        await db.SaveChangesAsync();

        async Task AddIfMissingAsync(string username, string? password, string scopes)
        {
            if (string.IsNullOrWhiteSpace(password) || await db.Users.AnyAsync(u => u.Username == username))
                return;

            var user = new User { Username = username, PasswordHash = "", Scopes = scopes };
            user.PasswordHash = hasher.HashPassword(user, password);
            db.Users.Add(user);
        }
    }
}
