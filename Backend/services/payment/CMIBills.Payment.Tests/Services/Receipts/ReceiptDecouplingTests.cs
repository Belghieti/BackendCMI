using System;
using System.Threading.Tasks;
using CMIBills.Payment.Events.EventHandlers;
using CMIBills.Payment.Receipts;
using CMIBills.Payment.Services.Etos;
using Microsoft.Extensions.Logging;
using Moq;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Receipts
{
    /// <summary>
    /// Covers the receipt-decoupling fix:
    ///  - Receipt.CreateForPayment must NOT force an empty QrCode (Oracle stores '' as NULL,
    ///    which violated the old NOT NULL column and rolled back the confirmed payment).
    ///  - PaymentReceiptsReceivedEventHandler persists the tickets out-of-band so a receipt
    ///    failure can never block / roll back the payment confirmation.
    /// </summary>
    public class ReceiptDecouplingTests
    {
        [Fact]
        public void CreateForPayment_ShouldLeaveQrCodeNull()
        {
            var receipt = Receipt.CreateForPayment(
                Guid.NewGuid(), "REF_123", ReceiptConsts.Templates.Porteur, "ticket-data");

            // null (not empty string) so Oracle does not reject it on the nullable column.
            receipt.QrCode.ShouldBeNull();
            receipt.Template.ShouldBe(ReceiptConsts.Templates.Porteur);
            receipt.Data.ShouldBe("ticket-data");
            receipt.ReceiptNumber.ShouldBe("REF_123-Porteur");
            receipt.Format.ShouldBe(ReceiptConsts.Formats.Text);
        }

        [Fact]
        public async Task Handler_ShouldForwardTicketsToReceiptsAppService()
        {
            var receiptsApp = new Mock<IReceiptsAppService>();
            receiptsApp
                .Setup(x => x.SaveForPaymentAsync(
                    It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>()))
                .Returns(Task.CompletedTask);

            var handler = new PaymentReceiptsReceivedEventHandler(
                receiptsApp.Object,
                new Mock<ILogger<PaymentReceiptsReceivedEventHandler>>().Object);

            var eto = new PaymentReceiptsReceivedEto
            {
                PaymentId = Guid.NewGuid(),
                PaymentReference = "REF_123",
                TicketPorteur = "customer-ticket",
                TicketCommercant = "merchant-ticket"
            };

            await handler.HandleEventAsync(eto);

            receiptsApp.Verify(x => x.SaveForPaymentAsync(
                eto.PaymentId, "REF_123", "customer-ticket", "merchant-ticket"), Times.Once);
        }

        [Fact]
        public async Task Handler_ShouldPropagatePaymentIdAndReference()
        {
            var captured = (id: Guid.Empty, reference: string.Empty);

            var receiptsApp = new Mock<IReceiptsAppService>();
            receiptsApp
                .Setup(x => x.SaveForPaymentAsync(
                    It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<string?>()))
                .Callback<Guid, string, string?, string?>((id, reference, _, _) => captured = (id, reference))
                .Returns(Task.CompletedTask);

            var handler = new PaymentReceiptsReceivedEventHandler(
                receiptsApp.Object,
                new Mock<ILogger<PaymentReceiptsReceivedEventHandler>>().Object);

            var paymentId = Guid.NewGuid();
            await handler.HandleEventAsync(new PaymentReceiptsReceivedEto
            {
                PaymentId = paymentId,
                PaymentReference = "REF_ABC",
                TicketPorteur = "p",
                TicketCommercant = null
            });

            captured.id.ShouldBe(paymentId);
            captured.reference.ShouldBe("REF_ABC");
        }
    }
}
