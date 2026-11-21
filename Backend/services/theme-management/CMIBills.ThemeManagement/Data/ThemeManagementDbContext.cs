using Microsoft.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore.DistributedEvents;
using Volo.Abp.EntityFrameworkCore.Modeling;
using CMIBills.ThemeManagement.Entities.CreditorThemes;
using CMIBills.ThemeManagement.CreditorThemes;

namespace CMIBills.ThemeManagement.Data;

[ConnectionStringName(DatabaseName)]
public class ThemeManagementDbContext :
    AbpDbContext<ThemeManagementDbContext>,
    IHasEventInbox,
    IHasEventOutbox
{
    public const string DbTablePrefix = "";
    public const string DbSchema = null;
    public const string EventDbSchema = "theme2";

    public const string DatabaseName = "ThemeManagement";

    // Entités métier
    public DbSet<CreditorTheme> CreditorThemes { get; set; }

    // Entités système
    public DbSet<IncomingEventRecord> IncomingEvents { get; set; }
    public DbSet<OutgoingEventRecord> OutgoingEvents { get; set; }

    public ThemeManagementDbContext(DbContextOptions<ThemeManagementDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Configuration des entités métier
        ConfigureCreditorThemes(builder);

        // Temporairement désactivé pour permettre les tests
        //builder.ConfigureEventInbox();
        //builder.ConfigureEventOutbox();

        builder.Entity<IncomingEventRecord>(b =>
        {
            b.ToTable($"{EventDbSchema}_EventInbox");
            b.ConfigureByConvention();
            b.Property(x => x.EventName).IsRequired().HasMaxLength(IncomingEventRecord.MaxEventNameLength);
            b.Property(x => x.EventData).IsRequired();

            b.HasIndex(x => new { x.Processed, x.CreationTime });
            b.HasIndex(x => x.MessageId);
        });
        builder.Entity<OutgoingEventRecord>(b =>
        {
            b.ToTable($"{EventDbSchema}_EventOutbox");
            b.ConfigureByConvention();
            b.Property(x => x.EventName).IsRequired().HasMaxLength(OutgoingEventRecord.MaxEventNameLength);
            b.Property(x => x.EventData).IsRequired();

            b.HasIndex(x => x.CreationTime);
        });
    }

    //private void ConfigureCreditorThemes(ModelBuilder builder)
    //{
    //    builder.Entity<CreditorTheme>(b =>
    //    {
    //        b.ToTable("CreditorThemes");
    //        b.ConfigureByConvention();

    //        // Clé primaire
    //        b.HasKey(x => x.Id);

    //        // Propriétés de base
    //        b.Property(x => x.CreditorId).IsRequired().HasMaxLength(CreditorThemeConsts.CreditorIdMaxLength);
    //        b.Property(x => x.CreditorName).IsRequired().HasMaxLength(CreditorThemeConsts.CreditorNameMaxLength);
    //        b.Property(x => x.CreditorShortName).IsRequired().HasMaxLength(CreditorThemeConsts.CreditorShortNameMaxLength);
    //        b.Property(x => x.LogoUrl).HasMaxLength(CreditorThemeConsts.LogoUrlMaxLength);
    //        b.Property(x => x.Version).IsRequired().HasMaxLength(CreditorThemeConsts.VersionMaxLength);

    //        // Index pour optimiser les requêtes
    //        b.HasIndex(x => x.CreditorId).IsUnique();
    //        b.HasIndex(x => x.IsActive);
    //        b.HasIndex(x => new { x.CreditorName, x.IsActive });

    //        // Configuration des Value Objects comme Owned Entities
    //        // BrandColors
    //        b.OwnsOne(x => x.BrandColors, brandColors =>
    //        {
    //            brandColors.Property(bc => bc.PrimaryColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //            brandColors.Property(bc => bc.SecondaryColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //            brandColors.Property(bc => bc.AccentColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //            brandColors.Property(bc => bc.BackgroundColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //            brandColors.Property(bc => bc.SurfaceColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //            brandColors.Property(bc => bc.TextColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //            brandColors.Property(bc => bc.TextSecondaryColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //            brandColors.Property(bc => bc.BorderColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //            brandColors.Property(bc => bc.SuccessColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //            brandColors.Property(bc => bc.WarningColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //            brandColors.Property(bc => bc.ErrorColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //            brandColors.Property(bc => bc.InfoColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //        });

    //        // Typography
    //        b.OwnsOne(x => x.Typography, typography =>
    //        {
    //            typography.Property(t => t.FontFamilyPrimary).IsRequired().HasMaxLength(CreditorThemeConsts.FontFamilyMaxLength);
    //            typography.Property(t => t.FontFamilySecondary).IsRequired().HasMaxLength(CreditorThemeConsts.FontFamilyMaxLength);
    //            typography.Property(t => t.FontSizeTitle).IsRequired();
    //            typography.Property(t => t.FontSizeSubtitle).IsRequired();
    //            typography.Property(t => t.FontSizeBody).IsRequired();
    //            typography.Property(t => t.FontSizeCaption).IsRequired();
    //            typography.Property(t => t.FontWeightBold).IsRequired();
    //            typography.Property(t => t.FontWeightMedium).IsRequired();
    //            typography.Property(t => t.FontWeightRegular).IsRequired();
    //            typography.Property(t => t.LineHeightTitle).IsRequired();
    //            typography.Property(t => t.LineHeightBody).IsRequired();
    //        });

    //        // UiElements
    //        b.OwnsOne(x => x.UiElements, uiElements =>
    //        {
    //            uiElements.Property(ui => ui.ButtonRadius).IsRequired();
    //            uiElements.Property(ui => ui.CardRadius).IsRequired();
    //            uiElements.Property(ui => ui.BorderWidth).IsRequired();
    //            uiElements.Property(ui => ui.ShadowElevation).IsRequired().HasMaxLength(CreditorThemeConsts.ShadowElevationMaxLength);
    //            uiElements.Property(ui => ui.AnimationDuration).IsRequired();
    //            uiElements.Property(ui => ui.FocusRingColor).IsRequired().HasMaxLength(CreditorThemeConsts.ColorMaxLength);
    //        });

    //        // DisplayPreferences
    //        b.OwnsOne(x => x.DisplayPreferences, displayPreferences =>
    //        {
    //            displayPreferences.Property(dp => dp.ShowLogoOnScreen).IsRequired();
    //            displayPreferences.Property(dp => dp.ShowLogoOnTicket).IsRequired();
    //            displayPreferences.Property(dp => dp.LogoPosition).IsRequired().HasMaxLength(CreditorThemeConsts.LogoPositionMaxLength);
    //            displayPreferences.Property(dp => dp.LogoSize).IsRequired().HasMaxLength(CreditorThemeConsts.LogoSizeMaxLength);
    //            displayPreferences.Property(dp => dp.ThemeMode).IsRequired().HasMaxLength(CreditorThemeConsts.ThemeModeMaxLength);
    //            displayPreferences.Property(dp => dp.CompactLayout).IsRequired();
    //            displayPreferences.Property(dp => dp.ShowCreditorName).IsRequired();
    //            displayPreferences.Property(dp => dp.ShowAmountHighlight).IsRequired();
    //            displayPreferences.Property(dp => dp.EnableAnimations).IsRequired();
    //            displayPreferences.Property(dp => dp.PaymentButtonStyle).IsRequired().HasMaxLength(CreditorThemeConsts.PaymentButtonStyleMaxLength);
    //        });
    //    });
    //}



    private void ConfigureCreditorThemes(ModelBuilder builder)
    {
        builder.Entity<CreditorTheme>(b =>
        {
            b.ToTable("CreditorThemes");
            b.ConfigureByConvention();

            // Primary key
            b.HasKey(x => x.Id);

            // Core columns
            b.Property(x => x.CreditorId).IsRequired().HasMaxLength(128);
            b.Property(x => x.CreditorName).IsRequired().HasMaxLength(256);
            b.Property(x => x.CreditorShortName).IsRequired().HasMaxLength(64);
            b.Property(x => x.LogoUrl).HasMaxLength(2048);
            b.Property(x => x.IsActive).IsRequired();

            // Optional legacy flat properties (matching your old schema)
            b.Property(x => x.TenantId);
            
            // === BrandColors mapped to flat columns ===
            b.OwnsOne(x => x.BrandColors, brand =>
            {
                brand.Property(p => p.PrimaryColor).HasColumnName("PrimaryColor").HasMaxLength(7);
                brand.Property(p => p.SecondaryColor).HasColumnName("SecondaryColor").HasMaxLength(7);
                brand.Property(p => p.AccentColor).HasColumnName("AccentColor").HasMaxLength(7);
                brand.Property(p => p.BackgroundColor).HasColumnName("BackgroundColor").HasMaxLength(7);
                brand.Property(p => p.SurfaceColor).HasColumnName("SurfaceColor").HasMaxLength(7);
                brand.Property(p => p.TextColor).HasColumnName("TextColor").HasMaxLength(7);
                brand.Property(p => p.TextSecondaryColor).HasColumnName("TextSecondaryColor").HasMaxLength(7);
                brand.Property(p => p.BorderColor).HasColumnName("BorderColor").HasMaxLength(7);
                brand.Property(p => p.SuccessColor).HasColumnName("SuccessColor").HasMaxLength(7);
                brand.Property(p => p.WarningColor).HasColumnName("WarningColor").HasMaxLength(7);
                brand.Property(p => p.ErrorColor).HasColumnName("ErrorColor").HasMaxLength(7);
                brand.Property(p => p.InfoColor).HasColumnName("InfoColor").HasMaxLength(7);
            });

            // === Typography mapped to flat columns ===
            b.OwnsOne(x => x.Typography, t =>
            {
                t.Property(p => p.FontFamilyPrimary).HasColumnName("FontFamilyPrimary").HasMaxLength(256);
                t.Property(p => p.FontFamilySecondary).HasColumnName("FontFamilySecondary").HasMaxLength(256);
                t.Property(p => p.FontSizeTitle).HasColumnName("FontSizeTitle");
                t.Property(p => p.FontSizeSubtitle).HasColumnName("FontSizeSubtitle");
                t.Property(p => p.FontSizeBody).HasColumnName("FontSizeBody");
                t.Property(p => p.FontSizeCaption).HasColumnName("FontSizeCaption");
                t.Property(p => p.FontWeightBold).HasColumnName("FontWeightBold");
                t.Property(p => p.FontWeightMedium).HasColumnName("FontWeightMedium");
                t.Property(p => p.FontWeightRegular).HasColumnName("FontWeightRegular");
                t.Property(p => p.LineHeightTitle).HasColumnName("LineHeightTitle");
                t.Property(p => p.LineHeightBody).HasColumnName("LineHeightBody");
            });

            // === UiElements mapped to flat columns ===
            b.OwnsOne(x => x.UiElements, ui =>
            {
                ui.Property(p => p.ButtonRadius).HasColumnName("ButtonRadius");
                ui.Property(p => p.CardRadius).HasColumnName("CardRadius");
                ui.Property(p => p.BorderWidth).HasColumnName("BorderWidth");
                ui.Property(p => p.ShadowElevation).HasColumnName("ShadowElevation").HasMaxLength(256);
                ui.Property(p => p.AnimationDuration).HasColumnName("AnimationDuration");
                ui.Property(p => p.FocusRingColor).HasColumnName("FocusRingColor").HasMaxLength(7);
            });

            // === DisplayPreferences mapped to flat columns ===
            b.OwnsOne(x => x.DisplayPreferences, dp =>
            {
                dp.Property(p => p.ShowLogoOnScreen).HasColumnName("ShowLogoOnScreen");
                dp.Property(p => p.ShowLogoOnTicket).HasColumnName("ShowLogoOnTicket");
                dp.Property(p => p.LogoPosition).HasColumnName("LogoPosition").HasMaxLength(32);
                dp.Property(p => p.LogoSize).HasColumnName("LogoSize").HasMaxLength(32);
                dp.Property(p => p.ThemeMode).HasColumnName("ThemeMode").HasMaxLength(32);
                dp.Property(p => p.CompactLayout).HasColumnName("CompactLayout");
                dp.Property(p => p.ShowCreditorName).HasColumnName("ShowCreditorName");
                dp.Property(p => p.ShowAmountHighlight).HasColumnName("ShowAmountHighlight");
                dp.Property(p => p.EnableAnimations).HasColumnName("EnableAnimations");
                dp.Property(p => p.PaymentButtonStyle).HasColumnName("PaymentButtonStyle").HasMaxLength(32);
            });

            // Indexes
            b.HasIndex(x => x.CreditorId).IsUnique();
            b.HasIndex(x => x.IsActive);
        });
    }

}
