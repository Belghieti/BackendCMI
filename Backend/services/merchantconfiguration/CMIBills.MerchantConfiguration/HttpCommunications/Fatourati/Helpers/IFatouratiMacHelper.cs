using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;

namespace CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Helpers
{
    public interface IFatouratiMacHelper
    {
        Task<string> GenerateForGetBillersAsync(GetBillersRequest request, CancellationToken cancellationToken = default);
        Task<string> GenerateForGetBillsAsync(GetBillsRequest request, CancellationToken cancellationToken = default);
        Task<string> GenerateForGetFormsAsync(GetFormsRequest request, CancellationToken cancellationToken = default);
    }
}
