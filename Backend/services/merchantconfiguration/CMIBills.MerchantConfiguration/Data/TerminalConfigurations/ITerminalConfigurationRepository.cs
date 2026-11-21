using CMIBills.MerchantConfiguration.Entities.Views;
using Volo.Abp.DependencyInjection;
namespace CMIBills.MerchantConfiguration.Data.TerminalConfigurations
{
    public interface ITerminalConfigurationRepository :ITransientDependency
    {
        Task<TerminalConfigurationView> GetByTerminalIdAsync(Guid terminalId);
    }
}
