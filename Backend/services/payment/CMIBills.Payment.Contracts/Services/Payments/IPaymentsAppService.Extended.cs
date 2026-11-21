using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.Payments;
using System.Collections.Generic;
using Volo.Abp.Application.Dtos;

namespace CMIBills.Payment.Payments
{
    public partial interface IPaymentsAppService
    {
        //Write your custom code here...
        /// <summary>
        /// Initiates a new payment process based on input from an external platform.
        /// It determines whether to push payment details directly or request method selection.
        /// </summary>
        /// <param name="input">The initial details of the transaction.</param>
        /// <returns>A reference for the payment and whether a method selection is needed.</returns>
        Task<InitiatePaymentResultDto> InitiatePaymentAsync(InitiatePaymentDto input);

        /// <summary>
        /// Gets the full details for a payment after a method has been selected by the TPE.
        /// This enriches the payment record with data from Fatourati.
        /// </summary>
        /// <param name="reference">The unique reference for the payment.</param>
        /// <param name="methodCode">The code of the method selected by the user (e.g., "paymentCard").</param>
        /// <param name="terminalCode">
        /// E7/S7.4 — optional echo of the terminal code carried by the <c>MethodSelection</c> push, which
        /// is how a multi-merchant box says which of its merchants it is answering for. Never
        /// authoritative: it is compared against the payment's own terminal row and the parent link is
        /// re-checked; nothing is looked up by it. Omitted leaves the call exactly as it was.
        /// </param>
        /// <returns>Fatourati details for the selected method to proceed on TPE.</returns>
        Task<CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati.GetImpayesResponse> GetPaymentDetailsAsync(string reference, string methodCode, string terminalCode = null);

        /// <summary>
        /// Receives the final status of a payment from the TPE and finalizes the transaction.
        /// This includes confirming with Fatourati and publishing events.
        /// </summary>
        /// <param name="input">The confirmation details, including success/failure status.</param>
        Task<PaymentConfirmationResultDto> UpdatePaymentStatusAsync(UpdatePaymentStatusDto input, PaymentOperationType operation);

        /// <summary>
        /// Retrieves the current status of a payment for monitoring or debugging purposes.
        /// </summary>
        /// <param name="reference">The unique reference for the payment.</param>
        /// <returns>The current status of the payment.</returns>
        Task<PaymentStatusDto> GetPaymentStatusAsync(string reference);

        Task<GetImpayesResponse> GetFatouratiImpaysAsync(GetFatouratiImpayesRequest request);

        Task<PaymentCreateDto> CreatePaymentAsync(CreatePaymentRequest request);


        Task<PaymentOperationResultDto> CancelPaymentAsync(PushCancelRequestDto input);
        Task<PaymentOperationResultDto> NotifyPaymentStatusAsync(NotifyPaymentStatusDto input);
        Task<LastBillResponseDto> RetrieveLastBillAsync(LastBillRequestDto input);
        /// <summary>
        /// MULTI-MERCHANT (E8/S8.2). <paramref name="terminalCode"/> names the MERCHANT this pull is made
        /// for. It is optional and defaults to the terminal that authenticated, which is what every
        /// Standalone TPE sends and keeps their behaviour identical. A HOST must supply it — a box has a
        /// null PDV and therefore nothing to pull a bill for; naming none is refused rather than
        /// answered from the box's own (absent) merchant chain.
        /// </summary>
        Task<PaymentHistoryDto> RetrieveLastBillFatouratiAsync(string terminalCode = null);
        Task<PagedResultDto<PaymentHistoryDto>> GetPaymentHistoryAsync(GetPaymentHistoryInput input);

        Task<PaymentQrCodeDto> GetPaymentQrCodeAsync(string reference);

        Task<PaymentHistoryDto> GetPaymentByReferenceAsync(string reference);

        Task<PaymentHistoryDto> DeclarePaymentAsync(DeclarePaymentRequest request);

        Task<PaymentStatusSyncResultDto> CheckPaymentStatusAsync(string reference);

        Task<PaymentConfirmationResultDto> CancelFromTpeAsync(TpeCancelRequestDto input);
        Task<PaymentConfirmationResultDto> CancelFromBackofficeAsync(BackofficeCancelRequestDto input);
    }
}