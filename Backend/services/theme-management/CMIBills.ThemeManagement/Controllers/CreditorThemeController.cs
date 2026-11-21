using System;
using System.Threading.Tasks;
using CMIBills.ThemeManagement.CreditorThemes;
using CMIBills.ThemeManagement.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.ThemeManagement.Controllers;

[Route("api/theme")]
[ApiController]
public class CreditorThemeController : AbpController
{
    private readonly ICreditorThemeAppService _themeAppService;

    public CreditorThemeController(ICreditorThemeAppService themeAppService)
    {
        _themeAppService = themeAppService;
    }

    // The reads are BACK-OFFICE reads, and only the back office calls them — the terminal receives its
    // theme through the terminal-configuration view blob, never through this API. So gating the reads with
    // the view permission (the same read-gate pattern BillersAppService uses) closes an anonymous
    // information route without touching any terminal path. Left open, GET /api/theme/{id} returns a
    // creditor/operator's full branding to anyone; the list route returns everyone's.

    // GET /api/theme - Liste paginée
    [HttpGet]
    [Authorize(ThemeManagementPermissions.CreditorThemes.Default)]
    public async Task<PagedResultDto<CreditorThemeDto>> GetListAsync([FromQuery] GetCreditorThemesInput input)
    {
        return await _themeAppService.GetListAsync(input);
    }

    // GET /api/theme/{creditorId} - Obtenir un thème par ID
    [HttpGet("{creditorId}")]
    [Authorize(ThemeManagementPermissions.CreditorThemes.Default)]
    public async Task<CreditorThemeDto> GetAsync(string creditorId)
    {
        return await _themeAppService.GetAsync(creditorId);
    }

    // GET /api/theme/active - Obtenir les thèmes actifs
    [HttpGet("active")]
    [Authorize(ThemeManagementPermissions.CreditorThemes.Default)]
    public async Task<ListResultDto<CreditorThemeDto>> GetActiveThemesAsync()
    {
        var themes = await _themeAppService.GetActiveThemesAsync();
        return new ListResultDto<CreditorThemeDto>(themes);
    }

    // GET /api/theme/exists/{creditorId} - Vérifier si un thème existe
    [HttpGet("exists/{creditorId}")]
    [Authorize(ThemeManagementPermissions.CreditorThemes.Default)]
    public async Task<bool> ExistsAsync(string creditorId)
    {
        return await _themeAppService.ExistsAsync(creditorId);
    }

    // POST /api/theme - Créer un nouveau thème
    [HttpPost]
    [Authorize(ThemeManagementPermissions.CreditorThemes.Create)] // F-59: gate at HTTP entry
    public async Task<CreditorThemeDto> CreateAsync(CreateCreditorThemeDto input)
    {
        return await _themeAppService.CreateAsync(input);
    }

    // POST /api/theme/generate-default - Générer un thème par défaut
    [HttpPost("generate-default")]
    [Authorize(ThemeManagementPermissions.CreditorThemes.Create)] // F-59: gate at HTTP entry
    public async Task<CreditorThemeDto> GenerateDefaultAsync(
        [FromQuery] string creditorId,
        [FromQuery] string creditorName,
        [FromQuery] string creditorShortName)
    {
        return await _themeAppService.GenerateDefaultThemeAsync(creditorId, creditorName, creditorShortName);
    }

    // PUT /api/theme/{creditorId} - Mettre à jour un thème
    [HttpPut("{creditorId}")]
    [Authorize(ThemeManagementPermissions.CreditorThemes.Edit)] // F-59: gate at HTTP entry
    public async Task<CreditorThemeDto> UpdateAsync(string creditorId, UpdateCreditorThemeDto input)
    {
        return await _themeAppService.UpdateAsync(creditorId, input);
    }

    // PUT /api/theme/{creditorId}/activate - Activer un thème
    [HttpPut("{creditorId}/activate")]
    [Authorize(ThemeManagementPermissions.CreditorThemes.Edit)] // F-59: gate at HTTP entry
    public async Task<CreditorThemeDto> ActivateAsync(string creditorId)
    {
        return await _themeAppService.ActivateAsync(creditorId);
    }

    // PUT /api/theme/{creditorId}/deactivate - Désactiver un thème
    [HttpPut("{creditorId}/deactivate")]
    [Authorize(ThemeManagementPermissions.CreditorThemes.Edit)] // F-59: gate at HTTP entry
    public async Task<CreditorThemeDto> DeactivateAsync(string creditorId)
    {
        return await _themeAppService.DeactivateAsync(creditorId);
    }

    // DELETE /api/theme/{creditorId} - Supprimer un thème
    [HttpDelete("{creditorId}")]
    [Authorize(ThemeManagementPermissions.CreditorThemes.Delete)] // F-59: gate at HTTP entry
    public async Task DeleteAsync(string creditorId)
    {
        await _themeAppService.DeleteAsync(creditorId);
    }

    // OPTIONS /api/theme - Support CORS
    [HttpOptions]
    public IActionResult Options()
    {
        Response.Headers.Add("Allow", "GET, POST, PUT, DELETE, OPTIONS");
        return Ok();
    }
}
