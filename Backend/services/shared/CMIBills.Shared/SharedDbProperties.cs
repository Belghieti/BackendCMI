namespace CMIBills.Shared;

public static class SharedDbProperties
{
    public static string DbTablePrefix { get; set; } = "Shared";

    public static string? DbSchema { get; set; } = null;

    public const string ConnectionStringName = "Shared";
}
