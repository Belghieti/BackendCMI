using CMIBills.MerchantConfiguration.Entities.Views;
using Microsoft.EntityFrameworkCore;

namespace CMIBills.MerchantConfiguration.Data.TerminalConfigurations
{
    public class EfCoreTerminalConfigurationRepository : ITerminalConfigurationRepository
    {
        private readonly MerchantConfigurationDbContext _dbContext;

        public EfCoreTerminalConfigurationRepository(MerchantConfigurationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <summary>
        /// The one read of <c>vw_terminal_configuration2</c> that exists, and it is keyed by id.
        ///
        /// <para>
        /// MULTI-MERCHANT (S3.3): it deliberately does NOT apply
        /// <see cref="TerminalConfigurationViewFilters.MerchantRowsOnly"/>. A Host appears in this view
        /// with a null merchant — the view LEFT JOINs the merchant chain — and fetched by its own id
        /// that row IS the answer: it is the device block a composed host configuration is built from.
        /// Any LIST-type read added here must apply the filter, or a box will be listed as a terminal
        /// with no merchant. See the remarks on <c>TerminalConfigurationViewFilters</c>.
        /// </para>
        /// </summary>
        public async Task<TerminalConfigurationView> GetByTerminalIdAsync(Guid terminalId)
        {
            return await _dbContext.TerminalConfigurationViews
                .AsNoTracking()
                .FirstOrDefaultAsync(t =>
                    t.TerminalInternalId == terminalId);
        }

        
    }
}
