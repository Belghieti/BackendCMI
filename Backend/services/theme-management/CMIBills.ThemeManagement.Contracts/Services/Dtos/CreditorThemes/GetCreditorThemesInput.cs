using System.ComponentModel.DataAnnotations;
using Volo.Abp.Application.Dtos;

namespace CMIBills.ThemeManagement.CreditorThemes;

/// <summary>
/// DTO pour récupérer une liste paginée de thèmes
/// </summary>
public class GetCreditorThemesInput : PagedAndSortedResultRequestDto
{
    [StringLength(100)]
    public string? Filter { get; set; }

    public bool? IsActive { get; set; }
}
