using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.TpeConfiguration.TpeConfiguration;

namespace CMIBills.TpeConfiguration.Data
{
    /// <summary>
    /// Contexte de base de données pour le service TPE Configuration
    /// </summary>
    [ConnectionStringName("TpeConfiguration")]
    public class TpeConfigurationDbContext : AbpDbContext<TpeConfigurationDbContext>
    {
        /// <summary>
        /// DbSet pour les configurations TPE
        /// </summary>
        public DbSet<TpeConfigurationEntity> TpeConfigurations { get; set; }

        /// <summary>
        /// Constructeur
        /// </summary>
        /// <param name="options">Options du contexte</param>
        public TpeConfigurationDbContext(DbContextOptions<TpeConfigurationDbContext> options)
            : base(options)
        {
        }

        /// <summary>
        /// Configuration du modèle
        /// </summary>
        /// <param name="optionsBuilder">Builder des options</param>
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                optionsBuilder.UseNpgsql("Host=192.168.88.131;Port=5432;Database=CMIBills;User ID=postgres;Password=***REMOVED***;Timeout=240;");
            }
        }

        /// <summary>
        /// Configuration du modèle
        /// </summary>
        /// <param name="builder">Builder du modèle</param>
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Configuration de l'entité TpeConfigurationEntity
            builder.Entity<TpeConfigurationEntity>(b =>
            {
                b.ToTable("TpeConfigurations");

                b.Property(x => x.Name)
                    .IsRequired()
                    .HasMaxLength(256);

                b.Property(x => x.Description)
                    .HasMaxLength(1000);

                b.Property(x => x.ConfigurationJson)
                    .IsRequired();

                b.Property(x => x.IsActive)
                    .HasDefaultValue(true);

                b.HasIndex(x => x.Name);
                b.HasIndex(x => x.IsActive);
            });
        }
    }
}