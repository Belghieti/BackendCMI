namespace KeycloakAdapter;

public static class KeycloakAdapterDbProperties
{
    public static string DbTablePrefix { get; set; } = "KeycloakAdapter";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "KeycloakAdapter";
}
