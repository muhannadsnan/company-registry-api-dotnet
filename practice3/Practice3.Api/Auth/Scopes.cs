namespace Practice3.Api.Auth;

// The scope names, written once: used for the policies and on the route groups.
// Each policy has the same name as its scope.
public static class Scopes
{
    public const string Read = "companies.read";
    public const string Import = "companies.import";
}