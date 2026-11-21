using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;

namespace CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Helpers
{
    public interface IFatouratiParser
    {
        GetBillersResponse ParseGetBillers(string xml);
        GetBillsResponse ParseGetBills(string xml);
        GetFormsResponse ParseGetForms(string xml);
    }
}
