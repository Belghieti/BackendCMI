using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CMIBills.SaasService.Data;

/* This class is needed for EF Core console commands
 * (like Add-Migration and Update-Database commands)
 * */
//public class SaasServiceDbContextFactory : IDesignTimeDbContextFactory<SaasServiceDbContext>
//{
//    [ModuleInitializer]
//    public static void Initialize()
//    {
//        // https://www.npgsql.org/efcore/release-notes/6.0.html#opting-out-of-the-new-timestamp-mapping-logic
//        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
//    }

//    public SaasServiceDbContext CreateDbContext(string[] args)
//    {
//        var builder = new DbContextOptionsBuilder<SaasServiceDbContext>()
//        .UseNpgsql(GetConnectionStringFromConfiguration(), b =>
//        {
//            b.MigrationsHistoryTable("__SaasService_Migrations");
//        });

//        return new SaasServiceDbContext(builder.Options);
//    }

//    private static string GetConnectionStringFromConfiguration()
//    {
//        return BuildConfiguration().GetConnectionString(SaasServiceDbContext.DatabaseName)
//               ?? throw new ApplicationException($"Could not find a connection string named '{SaasServiceDbContext.DatabaseName}'.");
//    }

//    private static IConfigurationRoot BuildConfiguration()
//    {
//        var builder = new ConfigurationBuilder()
//            .SetBasePath(Directory.GetCurrentDirectory())
//            .AddJsonFile("appsettings.json", optional: false);

//        return builder.Build();
//    }
//}

public class SaasServiceDbContextFactory : IDesignTimeDbContextFactory<SaasServiceDbContext>
{
    [ModuleInitializer]
    public static void Initialize()
    {
        // Opt-out of the new Npgsql timestamp mapping logic
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
    }

    public SaasServiceDbContext CreateDbContext(string[] args)
    {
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

        var builder = new DbContextOptionsBuilder<SaasServiceDbContext>();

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
                b.MigrationsHistoryTable("__SaasService_Migrations");
                b.UseOracleSQLCompatibility(compatibility);
            });
        }
        else
        {
            builder.UseNpgsql(connectionString, b =>
            {
                b.MigrationsHistoryTable("__SaasService_Migrations");
            });
        }

        return new SaasServiceDbContext(builder.Options);
    }

    private static string GetConnectionString(IConfigurationRoot configuration, string provider)
    {
        var prefix = provider.Equals("Oracle", StringComparison.OrdinalIgnoreCase) ? "Or_" : "";
        var key = $"ConnectionStrings:{prefix}{SaasServiceDbContext.DatabaseName}";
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
