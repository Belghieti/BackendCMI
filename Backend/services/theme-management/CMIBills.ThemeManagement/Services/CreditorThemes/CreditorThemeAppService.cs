using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.ThemeManagement.CreditorThemes;
using CMIBills.ThemeManagement.Data.CreditorThemes;
using CMIBills.ThemeManagement.Entities.CreditorThemes;
using CMIBills.ThemeManagement.ValueObjects;
using CMIBills.ThemeManagement.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Auditing;

namespace CMIBills.ThemeManagement.Services.CreditorThemes;

/// <summary>
/// Service d'application pour la gestion des thèmes de créanciers
/// Suit les bonnes pratiques ABP avec séparation des responsabilités
/// </summary>
[RemoteService(IsEnabled = false)]
public class CreditorThemeAppService : ThemeManagementAppService, ICreditorThemeAppService
{
    private readonly ICreditorThemeRepository _creditorThemeRepository;
    private readonly CreditorThemeManager _creditorThemeManager;
    private readonly ILogger<CreditorThemeAppService> _logger;

    public CreditorThemeAppService(
        ICreditorThemeRepository creditorThemeRepository,
        CreditorThemeManager creditorThemeManager,
        ILogger<CreditorThemeAppService> logger)
    {
        _creditorThemeRepository = creditorThemeRepository;
        _creditorThemeManager = creditorThemeManager;
        _logger = logger;
    }

    [Authorize(ThemeManagementPermissions.CreditorThemes.Create)] // F-59: re-enabled (was anonymous)
    [Audited]
    public async Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input)
    {
        _logger.LogInformation("Creating theme for creditor: {CreditorId}", input.CreditorId);

        // Mapper les DTOs vers les Value Objects
        var brandColors = input.BrandColors != null 
            ? ObjectMapper.Map<CreateBrandColorsDto, BrandColors>(input.BrandColors)
            : null;

        var typography = input.Typography != null
            ? ObjectMapper.Map<CreateTypographyDto, Typography>(input.Typography)
            : null;

        var uiElements = input.UiElements != null
            ? ObjectMapper.Map<CreateUiElementsDto, UiElements>(input.UiElements)
            : null;

        var displayPreferences = input.DisplayPreferences != null
            ? ObjectMapper.Map<CreateDisplayPreferencesDto, DisplayPreferences>(input.DisplayPreferences)
            : null;

        // Utiliser le Manager pour la logique métier
        var theme = await _creditorThemeManager.CreateAsync(
            input.CreditorId,
            input.CreditorName,
            input.CreditorShortName,
            input.LogoUrl,
            brandColors,
            typography,
            uiElements,
            displayPreferences
        );

        // Insérer le thème en base de données
        await _creditorThemeRepository.InsertAsync(theme, autoSave: true);

        _logger.LogInformation("Theme created successfully: {ThemeId} for Creditor: {CreditorId}",
            theme.Id, theme.CreditorId);

        return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);
    }

    [HttpGet("{creditorId}")]
    public async Task<CreditorThemeDto> GetAsync(string creditorId)
    {
        var theme = await _creditorThemeRepository.FindByCreditorIdAsync(creditorId);
        
        if (theme == null)
        {
            throw new BusinessException(ThemeManagementDomainErrorCodes.CreditorThemeNotFound)
                .WithData("CreditorId", creditorId);
        }

        return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);
    }

    [HttpGet]
    public async Task<PagedResultDto<CreditorThemeDto>> GetListAsync(GetCreditorThemesInput input)
    {
        var totalCount = await _creditorThemeRepository.GetCountAsync(input.Filter, input.IsActive);

        var themes = await _creditorThemeRepository.GetListAsync(
            input.SkipCount,
            input.MaxResultCount,
            input.Sorting ?? nameof(CreditorTheme.CreationTime),
            input.Filter,
            input.IsActive
        );

        return new PagedResultDto<CreditorThemeDto>(
            totalCount,
            ObjectMapper.Map<List<CreditorTheme>, List<CreditorThemeDto>>(themes)
        );
    }

    [Authorize(ThemeManagementPermissions.CreditorThemes.Edit)] // F-59: re-enabled (was anonymous)
    [Audited]
    public async Task<CreditorThemeDto> UpdateAsync(string creditorId, UpdateCreditorThemeDto input)
    {
        _logger.LogInformation("Updating theme for creditor: {CreditorId}", creditorId);

        var theme = await _creditorThemeRepository.FindByCreditorIdAsync(creditorId);
        if (theme == null)
        {
            throw new BusinessException(ThemeManagementDomainErrorCodes.CreditorThemeNotFound)
                .WithData("CreditorId", creditorId);
        }

        // Mapper les DTOs vers les Value Objects
        var brandColors = input.BrandColors != null
            ? ObjectMapper.Map<UpdateBrandColorsDto, BrandColors>(input.BrandColors)
            : null;

        var typography = input.Typography != null
            ? ObjectMapper.Map<UpdateTypographyDto, Typography>(input.Typography)
            : null;

        var uiElements = input.UiElements != null
            ? ObjectMapper.Map<UpdateUiElementsDto, UiElements>(input.UiElements)
            : null;

        var displayPreferences = input.DisplayPreferences != null
            ? ObjectMapper.Map<UpdateDisplayPreferencesDto, DisplayPreferences>(input.DisplayPreferences)
            : null;

        // Utiliser le Manager pour la mise à jour
        await _creditorThemeManager.UpdateAsync(
            theme,
            input.CreditorName,
            input.CreditorShortName,
            input.LogoUrl,
            brandColors,
            typography,
            uiElements,
            displayPreferences,
            input.IsActive
        );

        await _creditorThemeRepository.UpdateAsync(theme, autoSave: true);

        _logger.LogInformation("Theme updated successfully: {ThemeId} for Creditor: {CreditorId}",
            theme.Id, theme.CreditorId);

        return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);
    }

    [Authorize(ThemeManagementPermissions.CreditorThemes.Delete)] // F-59: re-enabled (was anonymous)
    [Audited]
    public async Task DeleteAsync(string creditorId)
    {
        _logger.LogInformation("Deleting theme for creditor: {CreditorId}", creditorId);

        await _creditorThemeRepository.DeleteByCreditorIdAsync(creditorId);

        _logger.LogInformation("Theme deleted successfully for Creditor: {CreditorId}", creditorId);
    }

    [Authorize(ThemeManagementPermissions.CreditorThemes.Edit)] // F-59: tightened from any-authenticated
    [Audited]
    public async Task<CreditorThemeDto> ActivateAsync(string creditorId)
    {
        _logger.LogInformation("Activating theme for creditor: {CreditorId}", creditorId);

        var theme = await _creditorThemeRepository.FindByCreditorIdAsync(creditorId);
        if (theme == null)
        {
            throw new BusinessException(ThemeManagementDomainErrorCodes.CreditorThemeNotFound)
                .WithData("CreditorId", creditorId);
        }

        theme.Activate();
        await _creditorThemeRepository.UpdateAsync(theme, autoSave: true);

        _logger.LogInformation("Theme activated successfully: {ThemeId} for Creditor: {CreditorId}",
            theme.Id, theme.CreditorId);

        return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);
    }

    [Authorize(ThemeManagementPermissions.CreditorThemes.Edit)] // F-59: tightened from any-authenticated
    [Audited]
    public async Task<CreditorThemeDto> DeactivateAsync(string creditorId)
    {
        _logger.LogInformation("Deactivating theme for creditor: {CreditorId}", creditorId);

        var theme = await _creditorThemeRepository.FindByCreditorIdAsync(creditorId);
        if (theme == null)
        {
            throw new BusinessException(ThemeManagementDomainErrorCodes.CreditorThemeNotFound)
                .WithData("CreditorId", creditorId);
        }

        theme.Deactivate();
        await _creditorThemeRepository.UpdateAsync(theme, autoSave: true);

        _logger.LogInformation("Theme deactivated successfully: {ThemeId} for Creditor: {CreditorId}",
            theme.Id, theme.CreditorId);

        return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);
    }

    [HttpGet("active")]
    public async Task<List<CreditorThemeDto>> GetActiveThemesAsync()
    {
        var themes = await _creditorThemeRepository.GetActiveThemesAsync();
        return ObjectMapper.Map<List<CreditorTheme>, List<CreditorThemeDto>>(themes);
    }

    public async Task<bool> ExistsAsync(string creditorId)
    {
        return await _creditorThemeRepository.ExistsAsync(creditorId);
    }

    [Authorize(ThemeManagementPermissions.CreditorThemes.Create)] // F-59: tightened from any-authenticated
    [Audited]
    public async Task<CreditorThemeDto> GenerateDefaultThemeAsync(
        string creditorId,
        string creditorName,
        string creditorShortName)
    {
        _logger.LogInformation("Generating default theme for creditor: {CreditorId}", creditorId);

        var theme = await _creditorThemeManager.GenerateDefaultThemeAsync(
            creditorId,
            creditorName,
            creditorShortName
        );

        _logger.LogInformation("Default theme generated successfully: {ThemeId} for Creditor: {CreditorId}",
            theme.Id, theme.CreditorId);

        return ObjectMapper.Map<CreditorTheme, CreditorThemeDto>(theme);
    }
}
