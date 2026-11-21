using System;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using CMIBills.ThemeManagement.Data.CreditorThemes;
using CMIBills.ThemeManagement.ValueObjects;

namespace CMIBills.ThemeManagement.Entities.CreditorThemes;

/// <summary>
/// Domain Service pour la gestion des thèmes de créanciers
/// Encapsule la logique métier complexe
/// </summary>
public class CreditorThemeManager : DomainService
{
    private readonly ICreditorThemeRepository _creditorThemeRepository;

    public CreditorThemeManager(ICreditorThemeRepository creditorThemeRepository)
    {
        _creditorThemeRepository = creditorThemeRepository;
    }

    /// <summary>
    /// Crée un nouveau thème de créancier avec validation métier
    /// </summary>
    public async Task<CreditorTheme> CreateAsync(
        string creditorId,
        string creditorName,
        string creditorShortName,
        string? logoUrl = null,
        BrandColors? brandColors = null,
        Typography? typography = null,
        UiElements? uiElements = null,
        DisplayPreferences? displayPreferences = null)
    {
        Check.NotNullOrWhiteSpace(creditorId, nameof(creditorId));
        Check.NotNullOrWhiteSpace(creditorName, nameof(creditorName));
        Check.NotNullOrWhiteSpace(creditorShortName, nameof(creditorShortName));

        // Vérifier que le thème n'existe pas déjà
        var existingTheme = await _creditorThemeRepository.FindByCreditorIdAsync(creditorId);
        if (existingTheme != null)
        {
            throw new BusinessException(ThemeManagementDomainErrorCodes.CreditorThemeAlreadyExists)
                .WithData("CreditorId", creditorId);
        }

        // Créer le thème avec des valeurs par défaut si nécessaire
        var theme = new CreditorTheme(
            creditorId, // L'ID est le même que le creditorId
            creditorId,
            creditorName,
            creditorShortName,
            logoUrl,
            brandColors,
            typography,
            uiElements,
            displayPreferences
        );

        return theme;
    }

    /// <summary>
    /// Met à jour un thème existant avec validation métier
    /// </summary>
    public async Task<CreditorTheme> UpdateAsync(
        CreditorTheme creditorTheme,
        string creditorName,
        string creditorShortName,
        string? logoUrl = null,
        BrandColors? brandColors = null,
        Typography? typography = null,
        UiElements? uiElements = null,
        DisplayPreferences? displayPreferences = null,
        bool? isActive = null)
    {
        Check.NotNull(creditorTheme, nameof(creditorTheme));
        Check.NotNullOrWhiteSpace(creditorName, nameof(creditorName));
        Check.NotNullOrWhiteSpace(creditorShortName, nameof(creditorShortName));

        // Mettre à jour les informations de base
        creditorTheme.SetCreditorInfo(creditorTheme.CreditorId, creditorName, creditorShortName);
        creditorTheme.SetLogoUrl(logoUrl);

        // Mettre à jour les composants du thème si fournis
        if (brandColors != null || typography != null || uiElements != null || displayPreferences != null)
        {
            creditorTheme.UpdateTheme(
                brandColors ?? creditorTheme.BrandColors,
                typography ?? creditorTheme.Typography,
                uiElements ?? creditorTheme.UiElements,
                displayPreferences ?? creditorTheme.DisplayPreferences
            );
        }

        // Mettre à jour le statut si fourni
        if (isActive.HasValue)
        {
            if (isActive.Value)
            {
                creditorTheme.Activate();
            }
            else
            {
                creditorTheme.Deactivate();
            }
        }

        return creditorTheme;
    }

    /// <summary>
    /// Génère un thème par défaut pour un créancier
    /// </summary>
    public async Task<CreditorTheme> GenerateDefaultThemeAsync(
        string creditorId,
        string creditorName,
        string creditorShortName)
    {
        Check.NotNullOrWhiteSpace(creditorId, nameof(creditorId));
        Check.NotNullOrWhiteSpace(creditorName, nameof(creditorName));
        Check.NotNullOrWhiteSpace(creditorShortName, nameof(creditorShortName));

        // Vérifier que le thème n'existe pas déjà
        var existingTheme = await _creditorThemeRepository.FindByCreditorIdAsync(creditorId);
        if (existingTheme != null)
        {
            return existingTheme;
        }

        // Créer un thème avec les valeurs par défaut
        var theme = new CreditorTheme(
            creditorId,
            creditorId,
            creditorName,
            creditorShortName,
            null, // Pas de logo par défaut
            new BrandColors(), // Couleurs par défaut
            new Typography(), // Typographie par défaut
            new UiElements(), // Éléments UI par défaut
            new DisplayPreferences() // Préférences par défaut
        );

        return await _creditorThemeRepository.InsertAsync(theme, autoSave: true);
    }

    /// <summary>
    /// Clone un thème existant pour un nouveau créancier
    /// </summary>
    public async Task<CreditorTheme> CloneThemeAsync(
        string sourceCreditorId,
        string targetCreditorId,
        string targetCreditorName,
        string targetCreditorShortName)
    {
        Check.NotNullOrWhiteSpace(sourceCreditorId, nameof(sourceCreditorId));
        Check.NotNullOrWhiteSpace(targetCreditorId, nameof(targetCreditorId));

        // Récupérer le thème source
        var sourceTheme = await _creditorThemeRepository.FindByCreditorIdAsync(sourceCreditorId);
        if (sourceTheme == null)
        {
            throw new BusinessException(ThemeManagementDomainErrorCodes.CreditorThemeNotFound)
                .WithData("CreditorId", sourceCreditorId);
        }

        // Vérifier que le thème cible n'existe pas déjà
        var existingTargetTheme = await _creditorThemeRepository.FindByCreditorIdAsync(targetCreditorId);
        if (existingTargetTheme != null)
        {
            throw new BusinessException(ThemeManagementDomainErrorCodes.CreditorThemeAlreadyExists)
                .WithData("CreditorId", targetCreditorId);
        }

        // Cloner le thème
        var clonedTheme = sourceTheme.CloneFor(targetCreditorId, targetCreditorName, targetCreditorShortName);

        return clonedTheme;
    }
}

/// <summary>
/// Codes d'erreur pour le domaine ThemeManagement
/// </summary>
public static class ThemeManagementDomainErrorCodes
{
    public const string CreditorThemeAlreadyExists = "ThemeManagement:CreditorThemeAlreadyExists";
    public const string CreditorThemeNotFound = "ThemeManagement:CreditorThemeNotFound";
}
