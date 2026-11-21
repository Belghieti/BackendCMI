namespace POSAuthClient;

public static class POSAuthClientDbProperties
{
    public static string DbTablePrefix { get; set; } = "POSAuthClient";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "POSAuthClient";
}
