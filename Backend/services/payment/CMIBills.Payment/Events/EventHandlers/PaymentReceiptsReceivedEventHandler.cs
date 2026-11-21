using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Distributed;
using CMIBills.Payment.Receipts;
using CMIBills.Payment.Services.Etos;

namespace CMIBills.Payment.Events.EventHandlers
{
    /// <summary>
    /// Persists the TPE-printed tickets (customer / merchant) as Receipts in its own
    /// unit of work, decoupled from the payment-confirmation transaction. Because this
    /// runs after the confirming UoW has committed, a receipt-persistence failure can
    /// never roll back a payment that Fatourati has already confirmed.
    /// </summary>
    public class PaymentReceiptsReceivedEventHandler :
        IDistributedEventHandler<PaymentReceiptsReceivedEto>,
        ITransientDependency
    {
        private readonly IReceiptsAppService _receiptsAppService;
        private readonly ILogger<PaymentReceiptsReceivedEventHandler> _logger;

        public PaymentReceiptsReceivedEventHandler(
            IReceiptsAppService receiptsAppService,
            ILogger<PaymentReceiptsReceivedEventHandler> logger)
        {
            _receiptsAppService = receiptsAppService;
            _logger = logger;
        }

        public async Task HandleEventAsync(PaymentReceiptsReceivedEto eventData)
        {
            _logger.LogInformation(
                "Persisting TPE tickets for payment {PaymentReference} (id {PaymentId})",
                eventData.PaymentReference, eventData.PaymentId);

            await _receiptsAppService.SaveForPaymentAsync(
                eventData.PaymentId,
                eventData.PaymentReference,
                eventData.TicketPorteur,
                eventData.TicketCommercant);
        }
    }
}
