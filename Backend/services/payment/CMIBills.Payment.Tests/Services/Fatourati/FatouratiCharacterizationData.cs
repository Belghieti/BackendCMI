// ---------------------------------------------------------------------------------------------
// CHARACTERIZATION TEST SUPPORT — S0.1 "the AquereurID oracle".
//
// Shared builders for the AquereurID characterization suite. Every value in here mirrors the
// PRODUCTION seed data / production defaults; nothing is invented. The two operator codes and the
// two secret keys are the ones actually seeded by
//   services/merchantconfiguration/CMIBills.MerchantConfiguration/Data/MerchantConfigurationDataSeeder.cs:191-192
// so the "which merchant signs this transaction" tests exercise a real, already-multi-merchant
// configuration.
//
// These files describe CURRENT behaviour. They are expected to be GREEN.
// A failure means either a real regression or a deliberate change that must be reviewed.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.Payments;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    internal static class FatouratiCharacterizationData
    {
        /// <summary>Operator seeded as the "correct" parent of the PDV used across the suite.</summary>
        public const string Operator789 = "789";

        /// <summary>The OTHER seeded operator — the one a client can supply to have its key sign.</summary>
        public const string Operator987 = "987";

        public const string SecretKey789 = "45DDA5795C9FA01C28DA0E0CBF2AF908";
        public const string SecretKey987 = "18B6DDC0668B5131CF610A9C758F11B4";

        /// <summary>A fixed, already-Fatourati-formatted server date so MACs are reproducible.</summary>
        public const string FixedDateServeur = "20260101120000";

        public const string PdvCode = "PDV001";
        public const string BillerCode = "0001";
        public const string BillCode = "01";
        public const string Store = "STORE001";
        public const string RefTxSysPmt = "P-AUTH-247905";
        public const string ExternalRef = "EXT-1";
        public const string CodeAutorisation = "247905";
        public const string EmpreintPaiement = "0000";
        public const decimal Amount = 1000m;

        /// <summary>
        /// Builds the Payment exactly as the production create flows build it: the only thing that
        /// varies between the "safe" (PDV-derived) and the "client-supplied" flows is which string
        /// lands in <c>operatorCode</c>.
        /// </summary>
        public static Payment.Payments.Payment NewPayment(
            string? operatorCode = Operator987,
            string? paymentMethod = PaymentMethodCodes.CARD,
            string? paymentChannel = Payment.Payments.PaymentConsts.DefaultPaymentChannel,
            decimal totalAmount = Amount,
            string? currency = "504",
            string? codeReconciliation = null,
            bool? isTotal = true,
            List<ImpayeParam>? articles = null,
            string? store = Store,
            string? pdvCode = PdvCode,
            string? transactionRef = null,
            string? refTxSysPmt = RefTxSysPmt,
            string? externalRef = ExternalRef,
            string? creancierId = BillerCode,
            string? creanceId = BillCode)
        {
            var id = Guid.NewGuid();

            return new Payment.Payments.Payment(
                id: id,
                reference: "REF_" + id,
                totalAmount: totalAmount,
                externalRef: externalRef,
                paymentStatus: PaymentStatus.Autorized,
                currency: currency,
                paymentMethod: paymentMethod,
                paymentMode: PaymentModeCodes.EXTRACTIVE,
                transactionRef: transactionRef,
                store: store,
                pdvCode: pdvCode,
                creancierId: creancierId,
                creanceId: creanceId,
                paymentChannel: paymentChannel,
                operatorCode: operatorCode,
                codeReconciliation: codeReconciliation,
                isTotal: isTotal,
                articles: articles,
                refTxSysPmt: refTxSysPmt);
        }

        /// <summary>A confirmation/annulation input that satisfies every production guard.</summary>
        public static UpdatePaymentStatusDto NewStatusInput(
            bool isSuccess = true,
            decimal montantTotalTTC = Amount,
            string? canalId = PdvCode,
            string? dateServeur = FixedDateServeur,
            string? codeAutorisation = CodeAutorisation,
            string? empreintPaiement = EmpreintPaiement,
            string? ticketPorteur = null,
            string? ticketCommercant = null,
            string? merchantBadge = null,
            string? last4Digits = null)
        {
            return new UpdatePaymentStatusDto
            {
                PaymentRef = "REF_X",
                IsSuccess = isSuccess,
                MontantTotalTTC = montantTotalTTC,
                CanalId = canalId!,
                DateServeur = dateServeur!,
                CodeAutorisation = codeAutorisation,
                EmpreintPaiement = empreintPaiement,
                TicketPorteur = ticketPorteur,
                TicketCommercant = ticketCommercant,
                MerchantBadge = merchantBadge,
                Last4Digits = last4Digits
            };
        }

        public static PdvCompleteInfo NewPdv(
            ReceiptPrintMode printMode = ReceiptPrintMode.SystemCaisse,
            string? printReceiptTypes = "BOTH")
        {
            return new PdvCompleteInfo
            {
                PdvId = Guid.NewGuid(),
                ActorId = Guid.NewGuid(),
                ParentActorId = Guid.NewGuid(),
                ActorCode = PdvCode,
                PrintMode = printMode,
                PrintReceiptTypes = printReceiptTypes
            };
        }

        /// <summary>
        /// The exact setConfirmation request whose golden MAC is pinned by the MAC tests.
        /// Field values match <see cref="NewPayment"/> + <see cref="NewStatusInput"/> as mapped by
        /// FatouratiRequestMapper.ToSetConfirmationRequest.
        /// </summary>
        public static SetConfirmationRequest NewSetConfirmationRequest(string aquereurId)
        {
            return new SetConfirmationRequest
            {
                AquereurID = aquereurId,
                TypeCanal = "9",
                ModeID = "1",                  // wire code — hashed (see the golden hash inputs below)
                InternalPaymentMethod = "1",   // key selection — card is the same digit in both vocabularies (ADR-002)
                CanalID = PdvCode,
                DateServeur = FixedDateServeur,
                CodeAutorisation = CodeAutorisation,
                CodeDevise = "504",
                CodeReconciliation = "",
                CreanceID = BillCode,
                CreancierID = BillerCode,
                EmpreintPaiement = EmpreintPaiement,
                ListeArticlesSelectionnes = new List<ArticleSelectionne>(),
                MontantTotalTTC = "1000.00",
                RefTxSysPmt = RefTxSysPmt,
                RefTxFatourati = ExternalRef,
                PaiementTotal = true,
                Location = Store,
                Params = new List<Param>(),
                MAC = string.Empty
            };
        }

        /// <summary>Same 15 fields as <see cref="NewSetConfirmationRequest"/>; the annulation MAC is byte-identical.</summary>
        public static SetAnnulationRequest NewSetAnnulationRequest(string aquereurId)
        {
            return new SetAnnulationRequest
            {
                AquereurID = aquereurId,
                TypeCanal = "9",
                ModeID = "1",                  // wire code — hashed (see the golden hash inputs below)
                InternalPaymentMethod = "1",   // key selection — card is the same digit in both vocabularies (ADR-002)
                CanalID = PdvCode,
                DateServeur = FixedDateServeur,
                CodeAutorisation = CodeAutorisation,
                CodeDevise = "504",
                CodeReconciliation = "",
                CreanceID = BillCode,
                CreancierID = BillerCode,
                EmpreintPaiement = EmpreintPaiement,
                ListeArticlesSelectionnes = new List<ArticleSelectionne>(),
                MontantTotalTTC = "1000.00",
                RefTxSysPmt = RefTxSysPmt,
                RefTxFatourati = ExternalRef,
                PaiementTotal = true,
                Location = Store,
                Params = new List<Param>(),
                MerchantBadge = "1",
                Last4Digits = null,
                MAC = string.Empty
            };
        }

        /// <summary>The getImpayes request whose golden MAC is pinned by the MAC tests.</summary>
        public static GetImpayesRequest NewGetImpayesRequest(string aquereurId)
        {
            return new GetImpayesRequest
            {
                AquereurID = aquereurId,
                TypeCanal = "9",
                ModeID = "1",                  // wire code — hashed (see the golden hash inputs below)
                InternalPaymentMethod = "1",   // key selection — card is the same digit in both vocabularies (ADR-002)
                CanalID = PdvCode,
                DateServeur = FixedDateServeur,
                CreanceID = BillCode,
                CreancierID = BillerCode,
                RefTxSysPmt = "",
                RefTxFatourati = "",
                Outlet = "",
                Location = PdvCode,
                CreancierVals = new List<CreancierVal>
                {
                    new CreancierVal { NomChamp = "token", ValeurChamp = "TOK-1" },
                    new CreancierVal { NomChamp = "amount", ValeurChamp = "200" }
                },
                MAC = string.Empty
            };
        }

        // ---- Golden MACs -------------------------------------------------------------------
        // Base64(MD5(UTF8(concatenation))) — recomputed from the production concatenation order in
        // FatouratiMacHelper. Changing ANY of these means the outbound signature changed.

        /// <summary>MD5/Base64 of "789PDV001tokenTOK-1amount200010001202601011200001 9" + SecretKey789.</summary>
        public const string GoldenGetImpayesMac789 = "WQ66wmm8UdAnaRQdKzk5SQ==";

        public const string GoldenGetImpayesMac987 = "ebN2ompg3m2n1w5slLwkIg==";

        public const string GoldenSetConfirmationMac789 = "HmpQOddJVgIK/GvX+ewzlg==";

        public const string GoldenSetConfirmationMac987 = "TuqUQV9Ru6e8ynyYTPbc5A==";

        /// <summary>The exact string FatouratiMacHelper hashes for the golden getImpayes request (789).</summary>
        public const string GoldenGetImpayesHashInput789 =
            "789PDV001tokenTOK-1amount200010001202601011200001945DDA5795C9FA01C28DA0E0CBF2AF908";

        /// <summary>The exact string FatouratiMacHelper hashes for the golden setConfirmation request (789).</summary>
        public const string GoldenSetConfirmationHashInput789 =
            "789PDV00124790550401000120260101120000000011000.00P-AUTH-247905EXT-1945DDA5795C9FA01C28DA0E0CBF2AF908";
    }
}
