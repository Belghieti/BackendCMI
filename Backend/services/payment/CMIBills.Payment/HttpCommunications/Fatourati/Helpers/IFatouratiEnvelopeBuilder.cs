using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;

namespace CMIBills.Payment.HttpCommunications.Fatourati.Helpers
{
    public interface IFatouratiEnvelopeBuilder
    {
        string BuildGetImpayes(GetImpayesRequest request);
        string BuildSetConfirmation(SetConfirmationRequest request);
        string BuildSetAnnulation(SetAnnulationRequest request);

    }
}
