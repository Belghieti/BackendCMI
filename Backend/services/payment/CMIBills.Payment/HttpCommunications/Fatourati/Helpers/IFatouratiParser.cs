using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;

namespace CMIBills.Payment.HttpCommunications.Fatourati.Helpers
{
    public interface IFatouratiParser
    {
        GetImpayesResponse ParseGetImpayes(string xml);
        SetConfirmationResponse ParseSetConfirmation(string xml);
        SetAnnulationResponse ParseSetAnnulation(string xml);
    }
}
