using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CMIBills.Creances.Data;

/* This class is needed for EF Core console commands
 * (like Add-Migration and Update-Database commands)
 * */
public class CreancesDbContextFactory : IDesignTimeDbContextFactory<CreancesDbContext>
{
    [ModuleInitializer]
    public static void Initialize()
    {
        // https://www.npgsql.org/efcore/release-notes/6.0.html#opting-out-of-the-new-timestamp-mapping-logic
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
    }
    
    public CreancesDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<CreancesDbContext>()
        .UseNpgsql(GetConnectionStringFromConfiguration(), b =>
        {
            b.MigrationsHistoryTable("__Creances_Migrations");
        });

        return new CreancesDbContext(builder.Options);
    }

    private static string GetConnectionStringFromConfiguration()
    {
        return BuildConfiguration().GetConnectionString(CreancesDbContext.DatabaseName)
               ?? throw new ApplicationException($"Could not find a connection string named '{CreancesDbContext.DatabaseName}'.");
    }

    private static IConfigurationRoot BuildConfiguration()
    {
        var builder = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false);

        return builder.Build();
    }
}
