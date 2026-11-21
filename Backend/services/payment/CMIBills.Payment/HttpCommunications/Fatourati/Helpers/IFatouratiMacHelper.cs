using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;

namespace CMIBills.Payment.HttpCommunications.Fatourati.Helpers
{
    public interface IFatouratiMacHelper
    {
        Task<string> GenerateForGetImpayesAsync(GetImpayesRequest request, CancellationToken cancellationToken = default);
        Task<string> GenerateForSetConfirmationAsync(SetConfirmationRequest request, CancellationToken cancellationToken = default);
        Task<string> GenerateForSetAnnulationAsync(SetAnnulationRequest request, CancellationToken cancellationToken = default);
    }
}
