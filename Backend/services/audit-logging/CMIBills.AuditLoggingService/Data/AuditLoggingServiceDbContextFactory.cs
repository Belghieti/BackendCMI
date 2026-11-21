using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CMIBills.AuditLoggingService.Data;

/* This class is needed for EF Core console commands
 * (like Add-Migration and Update-Database commands)
 * */
// public class AuditLoggingServiceDbContextFactory : IDesignTimeDbContextFactory<AuditLoggingServiceDbContext>
// {
//     [ModuleInitializer]
//     public static void Initialize()
//     {
//         // https://www.npgsql.org/efcore/release-notes/6.0.html#opting-out-of-the-new-timestamp-mapping-logic
//         AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
//     }
    
//     public AuditLoggingServiceDbContext CreateDbContext(string[] args)
//     {
//         var builder = new DbContextOptionsBuilder<AuditLoggingServiceDbContext>()
//         .UseNpgsql(GetConnectionStringFromConfiguration(), b =>
//         {
//             b.MigrationsHistoryTable("__AuditLoggingService_Migrations");
//         });

//         return new AuditLoggingServiceDbContext(builder.Options);
//     }

//     private static string GetConnectionStringFromConfiguration()
//     {
//         return BuildConfiguration().GetConnectionString(AuditLoggingServiceDbContext.DatabaseName)
//                ?? throw new ApplicationException($"Could not find a connection string named '{AuditLoggingServiceDbContext.DatabaseName}'.");
//     }

//     private static IConfigurationRoot BuildConfiguration()
//     {
//         var builder = new ConfigurationBuilder()
//             .SetBasePath(Directory.GetCurrentDirectory())
//             .AddJsonFile("appsettings.json", optional: false);

//         return builder.Build();
//     }
// }

public class AuditLoggingServiceDbContextFactory : IDesignTimeDbContextFactory<AuditLoggingServiceDbContext>
{
    [ModuleInitializer]
    public static void Initialize()
    {
        // Keeps compatibility with older Npgsql timestamp behavior
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
    }

    public AuditLoggingServiceDbContext CreateDbContext(string[] args)
    {
        var configuration = BuildConfiguration();

        var useOracle = configuration.GetValue<bool>("Database:Oracle:IsEnabled");
        var oracleVersion = configuration.GetValue<int>("Database:Oracle:Version");
        var usePostgreSQL = configuration.GetValue<bool>("Database:PostgreSQL:IsEnabled");

        // fallback to Database:Provider if both or neither are set
        if (useOracle == usePostgreSQL)
        {
            var provider = configuration["Database:Provider"] ?? "PostgreSQL";
            useOracle = provider.Equals("Oracle", StringComparison.OrdinalIgnoreCase);
        }

        var dbProvider = useOracle ? "Oracle" : "PostgreSQL";
        var connectionString = GetConnectionString(configuration, dbProvider);

        var builder = new DbContextOptionsBuilder<AuditLoggingServiceDbContext>();

        if (useOracle)
        {
            var compatibility = oracleVersion switch
            {
                23 => OracleSQLCompatibility.DatabaseVersion23,
                21 => OracleSQLCompatibility.DatabaseVersion21,
                19 => OracleSQLCompatibility.DatabaseVersion19,
                _  => OracleSQLCompatibility.DatabaseVersion21
            };

            builder.UseOracle(connectionString, b =>
            {
                b.MigrationsHistoryTable("__AuditLoggingService_Migrations");
                b.UseOracleSQLCompatibility(compatibility);
            });
        }
        else
        {
            builder.UseNpgsql(connectionString, b =>
            {
                b.MigrationsHistoryTable("__AuditLoggingService_Migrations");
            });
        }

        return new AuditLoggingServiceDbContext(builder.Options);
    }

    private static string GetConnectionString(IConfigurationRoot configuration, string provider)
    {
        // For Oracle, use "Or_" prefix; for PostgreSQL, use base name
        var prefix = provider.Equals("Oracle", StringComparison.OrdinalIgnoreCase) ? "Or_" : "";
        var key = $"ConnectionStrings:{prefix}{AuditLoggingServiceDbContext.DatabaseName}";
        var connectionString = configuration[key];

        if (string.IsNullOrEmpty(connectionString))
        {
            throw new ApplicationException(
                $"Could not find connection string '{key}' in appsettings.json");
        }

        return connectionString;
    }

    private static IConfigurationRoot BuildConfiguration()
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false);

        return builder.Build();
    }
}