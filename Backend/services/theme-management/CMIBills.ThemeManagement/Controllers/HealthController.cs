using System;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.ThemeManagement.CreditorThemes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.ThemeManagement.Controllers;

[Route("api/theme")]
[ApiController]
public class HealthController : AbpController
{
    private readonly ICreditorThemeAppService _themeAppService;

    public HealthController(ICreditorThemeAppService themeAppService)
    {
        _themeAppService = themeAppService;
    }

    // GET /api/theme/health - Health check du service
    [HttpGet("health")]
    public async Task<IActionResult> GetHealthAsync()
    {
        try
        {
            var totalThemes = await _themeAppService.GetListAsync(new GetCreditorThemesInput());
            var activeThemes = await _themeAppService.GetActiveThemesAsync();

            return Ok(new
            {
                Status = "Healthy",
                Timestamp = DateTime.UtcNow,
                Service = "ThemeManagement",
                Version = "2.0.0",
                Database = new
                {
                    TotalThemes = totalThemes.TotalCount,
                    ActiveThemes = activeThemes.Count
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                Status = "Unhealthy",
                Timestamp = DateTime.UtcNow,
                Error = ex.Message
            });
        }
    }

    // GET /api/theme/diagnostic - Diagnostic complet du service
    [Authorize] // F-61: gated (was anonymous)
    [HttpGet("diagnostic")]
    public async Task<IActionResult> GetDiagnosticAsync()
    {
        try
        {
            var totalThemes = await _themeAppService.GetListAsync(new GetCreditorThemesInput());
            var activeThemes = await _themeAppService.GetActiveThemesAsync();

            return Ok(new
            {
                Status = "Operational",
                Timestamp = DateTime.UtcNow,
                Service = "ThemeManagement v2.0",
                Endpoints = new
                {
                    GetList = "/api/theme",
                    GetById = "/api/theme/{creditorId}",
                    Create = "/api/theme",
                    Update = "/api/theme/{creditorId}",
                    Delete = "/api/theme/{creditorId}",
                    Health = "/api/theme/health",
                    ActiveThemes = "/api/theme/active"
                },
                Statistics = new
                {
                    TotalThemes = totalThemes.TotalCount,
                    ActiveThemes = activeThemes.Count,
                    InactiveThemes = totalThemes.TotalCount - activeThemes.Count
                },
                Features = new[]
                {
                    "CRUD complet des thèmes",
                    "Personnalisation couleurs (12 couleurs)",
                    "Configuration typographie complète",
                    "Paramètres UI/UX",
                    "Préférences d'affichage",
                    "Activation/Désactivation",
                    "Audit trail complet"
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                Status = "Error",
                Timestamp = DateTime.UtcNow,
                Error = ex.Message
            });
        }
    }

    // GET /api/theme/statistics - Statistiques détaillées
    [Authorize] // F-61: gated (was anonymous)
    [HttpGet("statistics")]
    public async Task<IActionResult> GetStatisticsAsync()
    {
        try
        {
            var allThemes = await _themeAppService.GetListAsync(new GetCreditorThemesInput());

            return Ok(new
            {
                Timestamp = DateTime.UtcNow,
                Summary = new
                {
                    TotalThemes = allThemes.TotalCount,
                    ActiveThemes = allThemes.Items.Count(t => t.IsActive),
                    InactiveThemes = allThemes.Items.Count(t => !t.IsActive)
                },
                Distribution = new
                {
                    ByStatus = allThemes.Items
                        .GroupBy(t => t.IsActive)
                        .Select(g => new
                        {
                            IsActive = g.Key,
                            Count = g.Count()
                        })
                },
                RecentActivity = new
                {
                    LastCreated = allThemes.Items
                        .OrderByDescending(t => t.CreationTime)
                        .FirstOrDefault()?.CreationTime,
                    LastModified = allThemes.Items
                        .OrderByDescending(t => t.LastModificationTime)
                        .FirstOrDefault()?.LastModificationTime
                }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                Error = ex.Message
            });
        }
    }

    // GET /api/theme/export - Export complet des thèmes
    [Authorize] // F-61: gated (was anonymous)
    [HttpGet("export")]
    public async Task<IActionResult> ExportAsync()
    {
        try
        {
            var allThemes = await _themeAppService.GetListAsync(new GetCreditorThemesInput
            {
                MaxResultCount = 1000 // F-61: capped (was int.MaxValue)
            });

            return Ok(new
            {
                ExportInfo = new
                {
                    ExportDate = DateTime.UtcNow,
                    Format = "JSON",
                    TotalRecords = allThemes.TotalCount
                },
                Themes = allThemes.Items
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new
            {
                Error = ex.Message
            });
        }
    }
}

