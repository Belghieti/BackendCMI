using System.Threading.Tasks;

namespace CMIBills.TpeConfiguration.Contracts;

public interface ITpeConfigurationAppService
{
    Task<object> GetConfigurationAsync();
    Task<object> UpdateConfigurationAsync(object configuration);
    Task<object> GetDiagnosticAsync();
}