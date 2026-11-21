using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using Shouldly;
using Volo.Abp.Data;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    /// <summary>
    /// Tests the pure static helpers backing the idempotency guard in GetPaymentDetailsAsync.
    /// Only the helpers are exercised here — the full PaymentsAppService has ~20 dependencies
    /// and is not constructed in unit tests.
    /// </summary>
    public class DetailsIdempotencyTests
    {
        [Fact]
        public void BuildImpayesResponseFromStoredPayment_ShouldUseStoredRefAmountAndArticles()
        {
            var externalRef = "FAT-REF-123456";
            var payment = CreatePayment(externalRef: externalRef, totalAmount: 2500m, currency: "504");
            payment.Articles = new List<ImpayeParam>
            {
                new ImpayeParam { IdArticle = "ART-1", PrixTTC = 1500m, TypeArticle = 0 },
                new ImpayeParam { IdArticle = "ART-2", PrixTTC = 1000m, TypeArticle = 0 },
            };

            var response = FatouratiRequestMapper.BuildImpayesResponseFromStoredPayment(payment);

            response.RefTxFatourati.ShouldBe(externalRef);
            response.MontantTotalTTC.ShouldBe(2500m);
            response.CodeDevise.ShouldBe("504");
            response.CodeRetour.ShouldBe("000");
            response.NbreCreances.ShouldBe(1);
            response.ImpayesParams.Count.ShouldBe(2);
        }

        [Fact]
        public void ExtractGlobalParamsFromExtraProperties_ShouldRoundTrip()
        {
            var payment = CreatePayment(externalRef: "FAT-REF-1", totalAmount: 1000m, currency: "504");

            // Mimic what MapGlobalParamsToExtraProperties writes for two params.
            payment.SetProperty("isAnnul_Libelle", "Annulation autorisée");
            payment.SetProperty("isAnnul_NomChamp", "isAnnul");
            payment.SetProperty("isAnnul_ValeurChamp", "A");

            payment.SetProperty("storeName_Libelle", "Nom du magasin");
            payment.SetProperty("storeName_NomChamp", "storeName");
            payment.SetProperty("storeName_ValeurChamp", "STORE001");

            var globalParams = FatouratiRequestMapper.ExtractGlobalParamsFromExtraProperties(payment);

            globalParams.Count.ShouldBe(2);

            var isAnnul = globalParams.Single(gp => gp.NomChamp == "isAnnul");
            isAnnul.ValeurChamp.ShouldBe("A");
            isAnnul.Libelle.ShouldBe("Annulation autorisée");

            var storeName = globalParams.Single(gp => gp.NomChamp == "storeName");
            storeName.ValeurChamp.ShouldBe("STORE001");
            storeName.Libelle.ShouldBe("Nom du magasin");
        }

        [Fact]
        public void BuildImpayesResponseFromStoredPayment_NoGlobalParams_ShouldReturnEmptyList()
        {
            var payment = CreatePayment(externalRef: "FAT-REF-2", totalAmount: 750m, currency: "504");

            var response = FatouratiRequestMapper.BuildImpayesResponseFromStoredPayment(payment);

            response.GlobalParams.ShouldNotBeNull();
            response.GlobalParams.ShouldBeEmpty();
        }

        private Payment.Payments.Payment CreatePayment(string externalRef, decimal totalAmount, string currency)
        {
            var id = Guid.NewGuid();
            return new Payment.Payments.Payment(
                id: id,
                reference: $"REF_{id}",
                totalAmount: totalAmount,
                externalRef: externalRef,
                paymentStatus: PaymentStatus.PushedWaitingApp2App,
                currency: currency,
                paymentMethod: PaymentMethodCodes.CARD,
                paymentMode: PaymentModeCodes.TPE_PUSH,
                pdvCode: "PDV001",
                terminalId: Guid.NewGuid(),
                terminalRef: "TERM001",
                operatorCode: "OP001",
                creancierId: "CRED001",
                creanceId: "CREANCE001",
                store: "STORE001",
                merchantCode: "MERCH001",
                refTxSysPmt: "P-AUTH-247905"
            );
        }
    }
}
