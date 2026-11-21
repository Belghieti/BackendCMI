using CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations;
using System;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.TpeConfiguration
{
    /// <summary>
    /// Interface du service d'application pour la gestion de la configuration TPE
    /// Suit le pattern CRUD standard d'ABP pour être automatiquement découvert
    /// </summary>
    public interface ITerminalConfigurationAppService : IApplicationService
    {
        Task<TpeConfigurationDto> GetTpeConfigurationAsync(Guid terminalId);

        /// <summary>
        /// MULTI-MERCHANT (S5.1 / ADR-009). The configuration of one physical box: the device block,
        /// plus today's <see cref="TpeConfigurationDto"/> once per merchant standing on it.
        ///
        /// <para>
        /// It runs the SAME unchanged view once per row — the box and each merchant — and composes in
        /// C#. The view is not modified, the nearest-wins CTE is not modified, and each row keeps its
        /// own <c>TerminalConfigurationView:{id}</c> cache entry. Only the composition is new, and it
        /// is not cached (see the remarks on the implementation).
        /// </para>
        ///
        /// <para>
        /// <see cref="GetTpeConfigurationAsync"/> is untouched by this and stays the answer for a
        /// standalone terminal (S5.3).
        /// </para>
        /// </summary>
        Task<HostConfigurationDto> GetHostConfigurationAsync(Guid hostId);

        /// <summary>
        /// Manual escape hatch for the terminal-config cache strategy: force-evict this terminal's
        /// cached configuration so the next read re-fetches fresh from the DB. The primary freshness
        /// paths are the 60s TTL + change events; this is for ops/testing "refresh now".
        /// </summary>
        Task InvalidateConfigCacheAsync(Guid terminalId);
    }
}