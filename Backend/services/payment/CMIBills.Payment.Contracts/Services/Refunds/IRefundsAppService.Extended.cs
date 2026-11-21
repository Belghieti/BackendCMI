using CMIBills.Payment.Services.Dtos.Notifications;
using CMIBills.Payment.Services.Dtos.Refunds;

namespace CMIBills.Payment.Refunds
{
    public partial interface IRefundsAppService
    {
        //Write your custom code here...

        /// <summary>
        /// Records a refund CMI has already executed. We never refuse it: we only validate that
        /// we can attach it to a payment, then record it and reflect its real outcome.
        /// Replaying the same notification returns the existing result instead of duplicating it.
        /// </summary>
        Task<RefundNotificationResultDto> ProcessRefundNotificationAsync(NotificationElementDto input);
    }
}
