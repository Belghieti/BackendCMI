using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Volo.Abp.BlobStoring.Database;
using Volo.Abp.BlobStoring.Database.EntityFrameworkCore;

namespace CMIBills.AdministrationService.Data;

/* This class is needed for EF Core console commands
 * To Add Add New Migration, execute the following command a command-line terminal in this project's root folder:
 * 
 *   dotnet ef migrations add "My_Migration_Name" -c BlobStoringDbContext -o Migrations/BlobStoring
 * 
 * */
// public class BlobStoringDbContextFactory : IDesignTimeDbContextFactory<BlobStoringDbContext>
// {
//     [ModuleInitializer]
//     public static void Initialize()
//     {
//         // https://www.npgsql.org/efcore/release-notes/6.0.html#opting-out-of-the-new-timestamp-mapping-logic
//         AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
//     }
    
//     public BlobStoringDbContext CreateDbContext(string[] args)
//     {
//         var builder = new DbContextOptionsBuilder<BlobStoringDbContext>()
//             .UseNpgsql(GetConnectionStringFromConfiguration(), b =>
//             {
//                 b.MigrationsHistoryTable("__AbpBlobStoring_Migrations");
//                 b.MigrationsAssembly(typeof(CMIBillsAdministrationServiceModule).Assembly.GetName().Name);
//             });

//         return new BlobStoringDbContext(builder.Options);
//     }

//     private static string GetConnectionStringFromConfiguration()
//     {
//         return BuildConfiguration().GetConnectionString(AbpBlobStoringDatabaseDbProperties.ConnectionStringName) 
//                ?? throw new ApplicationException($"Could not find a connection string named '{AbpBlobStoringDatabaseDbProperties.ConnectionStringName}'.");
//     }

//     private static IConfigurationRoot BuildConfiguration()
//     {
//         var builder = new ConfigurationBuilder()
//             .SetBasePath(Directory.GetCurrentDirectory())
//             .AddJsonFile("appsettings.json", optional: false);

//         return builder.Build();
//     }
// }



public class BlobStoringDbContextFactory : IDesignTimeDbContextFactory<BlobStoringDbContext>
{
    [ModuleInitializer]
    public static void Initialize()
    {
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
    }

    public BlobStoringDbContext CreateDbContext(string[] args)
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

        var builder = new DbContextOptionsBuilder<BlobStoringDbContext>();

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
                b.MigrationsHistoryTable("__AbpBlobStoring_Migrations");
                b.UseOracleSQLCompatibility(compatibility);
                b.MigrationsAssembly(typeof(CMIBillsAdministrationServiceModule).Assembly.GetName().Name);
            });
        }
        else
        {
            builder.UseNpgsql(connectionString, b =>
            {
                b.MigrationsHistoryTable("__AbpBlobStoring_Migrations");
                b.MigrationsAssembly(typeof(CMIBillsAdministrationServiceModule).Assembly.GetName().Name);
            });
        }

        return new BlobStoringDbContext(builder.Options);
    }

    private static string GetConnectionString(IConfigurationRoot configuration, string provider)
    {
        var prefix = provider.Equals("Oracle", StringComparison.OrdinalIgnoreCase) ? "Or_" : "";
        var key = $"ConnectionStrings:{prefix}{AbpBlobStoringDatabaseDbProperties.ConnectionStringName}";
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