using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;

namespace CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Helpers
{
    public interface IFatouratiEnvelopeBuilder
    {
        string BuildGetBillers(GetBillersRequest request);
        string BuildGetBills(GetBillsRequest request);
        string BuildGetForms(GetFormsRequest request);

    }
}
