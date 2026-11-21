using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using CMIBills.ThemeManagement.ValueObjects;
using CMIBills.ThemeManagement.CreditorThemes;
using Volo.Abp.MultiTenancy;

namespace CMIBills.ThemeManagement.Entities.CreditorThemes;

/// <summary>
/// Entité représentant un thème de créancier
/// </summary>
public class CreditorTheme : FullAuditedAggregateRoot<string>, IMultiTenant
{
    public virtual Guid? TenantId { get; set; }

    public string CreditorId { get; private set; } = string.Empty;
    public string CreditorName { get; private set; } = string.Empty;
    public string CreditorShortName { get; private set; } = string.Empty;
    public string? LogoUrl { get; private set; }

    // Value Objects pour les composants de thème
    public BrandColors BrandColors { get; private set; } = default!;
    public Typography Typography { get; private set; } = default!;
    public UiElements UiElements { get; private set; } = default!;
    public DisplayPreferences DisplayPreferences { get; private set; } = default!;

    // Métadonnées
    public bool IsActive { get; private set; }
    public string Version { get; private set; } = string.Empty;

    // Constructeur privé pour EF Core
    private CreditorTheme()
    {
    }

    /// <summary>
    /// Constructeur interne utilisé par le Manager
    /// </summary>
    internal CreditorTheme(
        string id,
        string creditorId,
        string creditorName,
        string creditorShortName,
        string? logoUrl = null,
        BrandColors? brandColors = null,
        Typography? typography = null,
        UiElements? uiElements = null,
        DisplayPreferences? displayPreferences = null)
        : base(id)
    {
        SetCreditorInfo(creditorId, creditorName, creditorShortName);
        SetLogoUrl(logoUrl);

        // Initialiser avec valeurs par défaut si null
        BrandColors = brandColors ?? new BrandColors();
        Typography = typography ?? new Typography();
        UiElements = uiElements ?? new UiElements();
        DisplayPreferences = displayPreferences ?? new DisplayPreferences();

        IsActive = CreditorThemeConsts.DefaultValues.DefaultIsActive;
        Version = CreditorThemeConsts.DefaultValues.DefaultVersion;
    }

    /// <summary>
    /// Met à jour les informations du créancier
    /// </summary>
    public void SetCreditorInfo(string creditorId, string creditorName, string creditorShortName)
    {
        CreditorId = Check.NotNullOrWhiteSpace(
            creditorId,
            nameof(creditorId),
            CreditorThemeConsts.CreditorIdMaxLength
        );

        CreditorName = Check.NotNullOrWhiteSpace(
            creditorName,
            nameof(creditorName),
            CreditorThemeConsts.CreditorNameMaxLength
        );

        CreditorShortName = Check.NotNullOrWhiteSpace(
            creditorShortName,
            nameof(creditorShortName),
            CreditorThemeConsts.CreditorShortNameMaxLength
        );
    }

    /// <summary>
    /// Met à jour l'URL du logo
    /// </summary>
    public void SetLogoUrl(string? logoUrl)
    {
        if (!string.IsNullOrWhiteSpace(logoUrl))
        {
            Check.Length(
                logoUrl,
                nameof(logoUrl),
                CreditorThemeConsts.LogoUrlMaxLength
            );
        }

        LogoUrl = logoUrl;
    }

    /// <summary>
    /// Met à jour le thème complet
    /// </summary>
    public void UpdateTheme(
        BrandColors brandColors,
        Typography typography,
        UiElements uiElements,
        DisplayPreferences displayPreferences)
    {
        BrandColors = Check.NotNull(brandColors, nameof(brandColors));
        Typography = Check.NotNull(typography, nameof(typography));
        UiElements = Check.NotNull(uiElements, nameof(uiElements));
        DisplayPreferences = Check.NotNull(displayPreferences, nameof(displayPreferences));
    }

    /// <summary>
    /// Met à jour les couleurs de la marque
    /// </summary>
    public void UpdateBrandColors(BrandColors brandColors)
    {
        BrandColors = Check.NotNull(brandColors, nameof(brandColors));
    }

    /// <summary>
    /// Met à jour la typographie
    /// </summary>
    public void UpdateTypography(Typography typography)
    {
        Typography = Check.NotNull(typography, nameof(typography));
    }

    /// <summary>
    /// Met à jour les éléments UI
    /// </summary>
    public void UpdateUiElements(UiElements uiElements)
    {
        UiElements = Check.NotNull(uiElements, nameof(uiElements));
    }

    /// <summary>
    /// Met à jour les préférences d'affichage
    /// </summary>
    public void UpdateDisplayPreferences(DisplayPreferences displayPreferences)
    {
        DisplayPreferences = Check.NotNull(displayPreferences, nameof(displayPreferences));
    }

    /// <summary>
    /// Active le thème
    /// </summary>
    public void Activate()
    {
        IsActive = true;
    }

    /// <summary>
    /// Désactive le thème
    /// </summary>
    public void Deactivate()
    {
        IsActive = false;
    }

    /// <summary>
    /// Clone le thème pour un nouveau créancier
    /// </summary>
    public CreditorTheme CloneFor(string newCreditorId, string newCreditorName, string newCreditorShortName)
    {
        return new CreditorTheme(
            newCreditorId,
            newCreditorId,
            newCreditorName,
            newCreditorShortName,
            LogoUrl,
            BrandColors,
            Typography,
            UiElements,
            DisplayPreferences
        );
    }
}
