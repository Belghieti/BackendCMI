// ---------------------------------------------------------------------------------------------
// ADR-002 / requester decision Q3 — the last-bill pull hands the TPE the INTERNAL payment-method code,
// like every other TPE-facing field. It used to hand back the aggregator's names for card and QR
// (PAYMENT_CARD / QR_CODE_FATOURATI) and the raw digit for cash and cheque: one field, two vocabularies.
//
// This is the one TPE-visible contract change of the modeID work and the endpoint had no test at all,
// so the whole read path is exercised: a payment row through the real repository, the real app service.
// ---------------------------------------------------------------------------------------------

using System.Threading.Tasks;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.Payments;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class LastBillPaymentMethodVocabularyTests : FatouratiFlowCharacterizationBase
    {
        [Theory]
        [InlineData(PaymentMethodCodes.CARD)]      // used to come back as "PAYMENT_CARD"
        [InlineData(PaymentMethodCodes.FATOURATI)] // used to come back as "QR_CODE_FATOURATI"
        [InlineData(PaymentMethodCodes.CASH)]      // was already the raw digit — one vocabulary now, not two
        [InlineData(PaymentMethodCodes.CHEQUE)]
        public async Task RetrieveLastBill_HandsTheTpeTheInternalCode(string internalCode)
        {
            var payment = FatouratiCharacterizationData.NewPayment(
                operatorCode: ParentOperatorCode, paymentMethod: internalCode, pdvCode: PdvCode);
            payment.TerminalRef = TerminalCode; // the repository keys the last bill on (PdvCode, TerminalRef)

            await WithUnitOfWorkAsync(() =>
                ServiceProvider.GetRequiredService<IPaymentRepository>().InsertAsync(payment, autoSave: true));

            var dto = await WithUnitOfWorkAsync(() => CreateFlowSut().RetrieveLastBillAsync(
                new LastBillRequestDto { PdvCode = PdvCode, TerminalId = TerminalCode }));

            dto.PaymentMethod.ShouldBe(internalCode);
            dto.PaymentMethod.ShouldNotBe("PAYMENT_CARD");
            dto.PaymentMethod.ShouldNotBe("QR_CODE_FATOURATI");
            dto.TokenRef.ShouldBe(payment.TransactionRef);
            dto.PdvCode.ShouldBe(PdvCode);
        }
    }
}
