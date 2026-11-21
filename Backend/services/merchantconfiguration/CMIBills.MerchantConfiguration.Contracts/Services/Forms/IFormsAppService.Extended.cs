using CMIBills.MerchantConfiguration.Services.Dtos.Bills;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;

namespace CMIBills.MerchantConfiguration.Forms
{
    public partial interface IFormsAppService
    {
        //Write your custom code here...

        /// <summary>
        /// Gets the active form for a specific bill (latest version)
        /// </summary>
        Task<FormDto> GetFormByBillIdAsync(Guid billId);

        /// <summary>
        /// Gets all forms for a specific bill (all versions)
        /// </summary>
        Task<List<FormDto>> GetFormsByBillIdAsync(Guid billId);

        /// <summary>
        /// Checks if a form exists for a specific bill
        /// </summary>
        Task<bool> HasFormForBillAsync(Guid billId);

        /// <summary>
        /// Get Form from Fatourati for a specific bill based on the provided request parameters
        /// </summary>
        Task<GetFormsResponse> GetFatouratiFormsAsync(FormsRequest request);

    }
}