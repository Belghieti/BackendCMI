namespace CMIBills.Shared.Authorization;

public static class AuthorizationDbProperties
{
    public static string DbTablePrefix { get; set; } = "Authorization";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "Authorization";
}
