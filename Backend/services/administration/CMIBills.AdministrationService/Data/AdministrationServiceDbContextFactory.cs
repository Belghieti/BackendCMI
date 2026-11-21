using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CMIBills.AdministrationService.Data;

/* This class is needed for EF Core console commands
 * To Add Add New Migration, execute the following command a command-line terminal in this project's root folder:
 * 
 *   dotnet ef migrations add "My_Migration_Name" -c AdministrationServiceDbContext -o Migrations
 * 
 * */
// public class AdministrationServiceDbContextFactory : IDesignTimeDbContextFactory<AdministrationServiceDbContext>
// {
//     [ModuleInitializer]
//     public static void Initialize()
//     {
//         // https://www.npgsql.org/efcore/release-notes/6.0.html#opting-out-of-the-new-timestamp-mapping-logic
//         AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
//     }

//     public AdministrationServiceDbContext CreateDbContext(string[] args)
//     {
//         AdministrationServiceEfCoreEntityExtensionMappings.Configure();

//         var builder = new DbContextOptionsBuilder<AdministrationServiceDbContext>()
//         .UseNpgsql(GetConnectionStringFromConfiguration(), b =>
//         {
//             b.MigrationsHistoryTable("__AdministrationService_Migrations");
//         });

//         return new AdministrationServiceDbContext(builder.Options);
//     }

//     private static string GetConnectionStringFromConfiguration()
//     {
//         return BuildConfiguration().GetConnectionString(AdministrationServiceDbContext.DatabaseName) 
//                ?? throw new ApplicationException($"Could not find a connection string named '{AdministrationServiceDbContext.DatabaseName}'.");
//     }

//     private static IConfigurationRoot BuildConfiguration()
//     {
//         var builder = new ConfigurationBuilder()
//             .SetBasePath(Directory.GetCurrentDirectory())
//             .AddJsonFile("appsettings.json", optional: false);

//         return builder.Build();
//     }
// }

/* This class is needed for EF Core console commands
 * (like Add-Migration and Update-Database commands)
 * */


public class AdministrationServiceDbContextFactory : IDesignTimeDbContextFactory<AdministrationServiceDbContext>
{
    [ModuleInitializer]
    public static void Initialize()
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
    }

    public AdministrationServiceDbContext CreateDbContext(string[] args)
    {
        AdministrationServiceEfCoreEntityExtensionMappings.Configure();

        var configuration = BuildConfiguration();
        var useOracle = configuration.GetValue<bool>("Database:Oracle:IsEnabled");
        var oracleVersion = configuration.GetValue<int>("Database:Oracle:Version");
        var usePostgreSQL = configuration.GetValue<bool>("Database:PostgreSQL:IsEnabled");

        if (useOracle == usePostgreSQL)
        {
            var provider = configuration["Database:Provider"] ?? "PostgreSQL";
            useOracle = provider.Equals("Oracle", StringComparison.OrdinalIgnoreCase);
        }

        var dbProvider = useOracle ? "Oracle" : "PostgreSQL";
        var connectionString = GetConnectionString(configuration, dbProvider);

        var builder = new DbContextOptionsBuilder<AdministrationServiceDbContext>();

        if (useOracle)
        {
            var compatibility = oracleVersion switch
            {
                23 => OracleSQLCompatibility.DatabaseVersion23,
                21 => OracleSQLCompatibility.DatabaseVersion21,
                19 => OracleSQLCompatibility.DatabaseVersion19,
                _ => OracleSQLCompatibility.DatabaseVersion21
            };

            builder.UseOracle(connectionString, b =>
            {
                b.MigrationsHistoryTable("__AdministrationService_Migrations");
                b.UseOracleSQLCompatibility(compatibility);
            });
        }
        else
        {
            builder.UseNpgsql(connectionString, b =>
            {
                b.MigrationsHistoryTable("__AdministrationService_Migrations");
            });
        }

        return new AdministrationServiceDbContext(builder.Options);
    }

    private static string GetConnectionString(IConfigurationRoot configuration, string provider)
    {
        var prefix = provider.Equals("Oracle", StringComparison.OrdinalIgnoreCase) ? "Or_" : "";
        var key = $"ConnectionStrings:{prefix}{AdministrationServiceDbContext.DatabaseName}";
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
        return new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .Build();
    }
}