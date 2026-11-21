using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace CMIBills.Payment.Receipts
{
    public partial interface IReceiptsAppService
    {
        Task SaveForPaymentAsync(Guid paymentId, string paymentReference, string? ticketPorteur, string? ticketCommercant);

        Task<List<ReceiptDto>> GetByPaymentReferenceAsync(string paymentReference, string? template = null);
    }
}
