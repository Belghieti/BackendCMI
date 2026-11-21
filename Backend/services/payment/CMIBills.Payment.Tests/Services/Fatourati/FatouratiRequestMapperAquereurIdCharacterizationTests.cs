// ---------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — S0.1 "the AquereurID oracle" (SEAM-1: the pure static mapper).
//
// These tests describe the CURRENT behaviour of FatouratiRequestMapper — the single place where
// the outbound Fatourati AquereurID (the field that decides WHICH MERCHANT'S SECRET KEY signs a
// transaction) is assigned. They are expected to be GREEN.
// A failure means either a real regression or a deliberate change that must be reviewed.
//
// UPDATED BY EPIC 1 / S1.2. The impayés assertion here used to record a KNOWN DEFECT as
// correct-for-today: MapImpayesToFatouratiRequest copied the client-supplied OperatorCode straight
// into AquereurID. It no longer can — the merchant identity is a required argument the app service
// supplies from the DERIVED operator (ADR-006) — so that test now asserts the body field is IGNORED.
// The two renamed tests carry a note saying what they asserted before.
//
// The CONFIRM / ANNULATION / MapPaymentToFatouratiRequest assertions are untouched: those read
// Payment.OperatorCode, which Epic 1 fixes at the point the entity is written, not here.
//
// Production under test:
//   services/payment/CMIBills.Payment/HttpCommunications/Fatourati/Helpers/FatouratiRequestMapper.cs
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Shared.Payments;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class FatouratiRequestMapperAquereurIdCharacterizationTests
    {
        #region CONFIRM — ToSetConfirmationRequest

        [Fact]
        public void Characterization_ToSetConfirmationRequest_AquereurId_IsPaymentOperatorCode_Verbatim()
        {
            var payment = FatouratiCharacterizationData.NewPayment(operatorCode: "987");
            var input = FatouratiCharacterizationData.NewStatusInput();
            var pdv = FatouratiCharacterizationData.NewPdv();

            var request = FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv);

            // THE oracle: AquereurID is read straight off the Payment, never re-derived from the PDV.
            request.AquereurID.ShouldBe("987");
        }

        [Fact]
        public void Characterization_ToSetConfirmationRequest_MapsEveryBaseFieldToItsCurrentValue()
        {
            var payment = FatouratiCharacterizationData.NewPayment(operatorCode: "987");
            var input = FatouratiCharacterizationData.NewStatusInput();
            var pdv = FatouratiCharacterizationData.NewPdv();

            var request = FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv);

            request.AquereurID.ShouldBe("987");
            request.TypeCanal.ShouldBe("9");
            request.ModeID.ShouldBe("1");
            request.CanalID.ShouldBe("PDV001");
            request.DateServeur.ShouldBe("20260101120000");
            request.RefTxSysPmt.ShouldBe("P-AUTH-247905");
            request.RefTxFatourati.ShouldBe("EXT-1");
            request.CreancierID.ShouldBe("0001");
            request.CreanceID.ShouldBe("01");
            request.MontantTotalTTC.ShouldBe("1000.00");
            request.CodeDevise.ShouldBe("504");
            request.CodeReconciliation.ShouldBe("");
            request.CodeAutorisation.ShouldBe("247905");
            request.EmpreintPaiement.ShouldBe("0000");
            request.PaiementTotal.ShouldBe(true);
            request.Location.ShouldBe("STORE001");

            // Never set by the mapper — it stays null all the way into the SOAP envelope.
            request.Outlet.ShouldBeNull();

            // The MAC is deliberately left empty here; the Fatourati*Service fills it in later.
            request.MAC.ShouldBe(string.Empty);

            // IsTotal == true collapses the article list to empty.
            request.ListeArticlesSelectionnes.ShouldBeEmpty();
        }

        [Fact]
        public void Characterization_ToSetConfirmationRequest_Success_EmitsFourReceiptParamsInOrder()
        {
            var payment = FatouratiCharacterizationData.NewPayment();
            var input = FatouratiCharacterizationData.NewStatusInput(isSuccess: true);
            var pdv = FatouratiCharacterizationData.NewPdv(
                printMode: ReceiptPrintMode.SystemCaisse,
                printReceiptTypes: "BOTH");

            var request = FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv);

            request.Params.Select(p => p.NomChamp).ShouldBe(
                new[] { "printMode", "printReceiptType", "customerReceipt", "merchantReceipt" });

            request.Params.Select(p => p.ValeurChamp).ShouldBe(
                new[] { "0", "BOTH", "", "" });
        }

        [Fact]
        public void Characterization_ToSetConfirmationRequest_DirectFromTpePrintMode_EmitsOne()
        {
            var payment = FatouratiCharacterizationData.NewPayment();
            var input = FatouratiCharacterizationData.NewStatusInput(
                ticketPorteur: "CUST-TICKET",
                ticketCommercant: "MERCH-TICKET");
            var pdv = FatouratiCharacterizationData.NewPdv(
                printMode: ReceiptPrintMode.DirectFromTpe,
                printReceiptTypes: "CUSTOMER");

            var request = FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv);

            request.Params.Select(p => p.ValeurChamp).ShouldBe(
                new[] { "1", "CUSTOMER", "CUST-TICKET", "MERCH-TICKET" });
        }

        [Fact]
        public void Characterization_ToSetConfirmationRequest_Failure_ReplacesAllParamsWithIsEchecAutorisation_AndIgnoresPdv()
        {
            var payment = FatouratiCharacterizationData.NewPayment(operatorCode: "987");
            var input = FatouratiCharacterizationData.NewStatusInput(isSuccess: false);

            // The failure branch never touches pdv — passing null must NOT throw.
            var request = FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, null!);

            request.Params.Count.ShouldBe(1);
            request.Params[0].NomChamp.ShouldBe("isEchecAutorisation");
            request.Params[0].ValeurChamp.ShouldBe("1");

            request.AquereurID.ShouldBe("987");
        }

        [Fact]
        public void Characterization_ToSetConfirmationRequest_SuccessWithNullPdv_ThrowsRawNullReferenceException()
        {
            // Not a UserFriendlyException, not a BusinessException — the success branch dereferences
            // pdv.PrintMode directly (FatouratiRequestMapper.cs:51).
            var payment = FatouratiCharacterizationData.NewPayment();
            var input = FatouratiCharacterizationData.NewStatusInput(isSuccess: true);

            Should.Throw<NullReferenceException>(
                () => FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, null!));
        }

        [Fact]
        public void Characterization_ToSetConfirmationRequest_PartialPayment_MapsEveryArticle()
        {
            var articles = new List<ImpayeParam>
            {
                new ImpayeParam { IdArticle = "ART-1", PrixTTC = 600m, TypeArticle = 0 },
                new ImpayeParam { IdArticle = "ART-2", PrixTTC = 400m, TypeArticle = 2 }
            };

            var payment = FatouratiCharacterizationData.NewPayment(isTotal: false, articles: articles);
            var input = FatouratiCharacterizationData.NewStatusInput();
            var pdv = FatouratiCharacterizationData.NewPdv();

            var request = FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv);

            request.PaiementTotal.ShouldBe(false);
            request.ListeArticlesSelectionnes.Select(a => a.IdArticle).ShouldBe(new[] { "ART-1", "ART-2" });
            request.ListeArticlesSelectionnes.Select(a => a.PrixTTC).ShouldBe(new[] { 600m, 400m });
            request.ListeArticlesSelectionnes.Select(a => a.TypeArticle).ShouldBe(new[] { 0, 2 });
        }

        #endregion

        #region ANNUL — ToSetAnnulationRequest

        [Fact]
        public void Characterization_ToSetAnnulationRequest_AquereurId_IsPaymentOperatorCode_Verbatim()
        {
            var payment = FatouratiCharacterizationData.NewPayment(operatorCode: "987");
            var input = FatouratiCharacterizationData.NewStatusInput();

            var request = FatouratiRequestMapper.ToSetAnnulationRequest(payment, input);

            request.AquereurID.ShouldBe("987");
            request.TypeCanal.ShouldBe("9");
            request.ModeID.ShouldBe("1");
            request.CanalID.ShouldBe("PDV001");
            request.DateServeur.ShouldBe("20260101120000");
            request.MontantTotalTTC.ShouldBe("1000.00");
            request.CodeDevise.ShouldBe("504");
            request.CodeReconciliation.ShouldBe("");
            request.Location.ShouldBe("STORE001");
            request.MAC.ShouldBe(string.Empty);
        }

        [Fact]
        public void Characterization_ToSetAnnulationRequest_TakesAuthorizationFieldsVerbatim_AndEmitsNoParams()
        {
            var payment = FatouratiCharacterizationData.NewPayment();
            var input = FatouratiCharacterizationData.NewStatusInput(
                codeAutorisation: "111222",
                empreintPaiement: "9999");

            var request = FatouratiRequestMapper.ToSetAnnulationRequest(payment, input);

            // Unlike the confirmation mapper, annulation applies NO defaulting to these two.
            request.CodeAutorisation.ShouldBe("111222");
            request.EmpreintPaiement.ShouldBe("9999");
            request.Params.ShouldBeEmpty();
        }

        [Fact]
        public void Characterization_ToSetAnnulationRequest_NullMerchantBadge_DefaultsToOne()
        {
            var payment = FatouratiCharacterizationData.NewPayment();
            var input = FatouratiCharacterizationData.NewStatusInput(merchantBadge: null);

            var request = FatouratiRequestMapper.ToSetAnnulationRequest(payment, input);

            request.MerchantBadge.ShouldBe("1");
            request.Last4Digits.ShouldBeNull();
        }

        [Fact]
        public void Characterization_ToSetAnnulationRequest_MerchantBadgeZeroWithLast4_IsAccepted()
        {
            var payment = FatouratiCharacterizationData.NewPayment();
            var input = FatouratiCharacterizationData.NewStatusInput(merchantBadge: "0", last4Digits: "4242");

            var request = FatouratiRequestMapper.ToSetAnnulationRequest(payment, input);

            request.MerchantBadge.ShouldBe("0");
            request.Last4Digits.ShouldBe("4242");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Characterization_ToSetAnnulationRequest_BlankCodeAutorisation_ThrowsUserFriendlyWithNoErrorCode(string? codeAutorisation)
        {
            var payment = FatouratiCharacterizationData.NewPayment();
            var input = FatouratiCharacterizationData.NewStatusInput(codeAutorisation: codeAutorisation);

            var ex = Should.Throw<UserFriendlyException>(
                () => FatouratiRequestMapper.ToSetAnnulationRequest(payment, input));

            ex.Message.ShouldBe("CodeAutorisation is required for annulation.");
            ex.Code.ShouldBeNull();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Characterization_ToSetAnnulationRequest_BlankEmpreintPaiement_ThrowsUserFriendlyWithNoErrorCode(string? empreintPaiement)
        {
            var payment = FatouratiCharacterizationData.NewPayment();
            var input = FatouratiCharacterizationData.NewStatusInput(empreintPaiement: empreintPaiement);

            var ex = Should.Throw<UserFriendlyException>(
                () => FatouratiRequestMapper.ToSetAnnulationRequest(payment, input));

            ex.Message.ShouldBe("EmpreintPaiement is required for annulation.");
            ex.Code.ShouldBeNull();
        }

        [Theory]
        [InlineData("2")]
        [InlineData("")]
        [InlineData("yes")]
        public void Characterization_ToSetAnnulationRequest_MerchantBadgeOutsideZeroOne_ThrowsUserFriendly(string merchantBadge)
        {
            var payment = FatouratiCharacterizationData.NewPayment();
            var input = FatouratiCharacterizationData.NewStatusInput(merchantBadge: merchantBadge);

            var ex = Should.Throw<UserFriendlyException>(
                () => FatouratiRequestMapper.ToSetAnnulationRequest(payment, input));

            ex.Message.ShouldBe("MerchantBadge must be 0 or 1.");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Characterization_ToSetAnnulationRequest_MerchantBadgeZeroWithoutLast4_ThrowsUserFriendly(string? last4Digits)
        {
            var payment = FatouratiCharacterizationData.NewPayment();
            var input = FatouratiCharacterizationData.NewStatusInput(merchantBadge: "0", last4Digits: last4Digits);

            var ex = Should.Throw<UserFriendlyException>(
                () => FatouratiRequestMapper.ToSetAnnulationRequest(payment, input));

            ex.Message.ShouldBe("Last4Digits is required when MerchantBadge is 0.");
        }

        [Fact]
        public void Characterization_ToSetAnnulationRequest_AmountGuardRunsBeforeTheAnnulationGuards()
        {
            // Every annulation-specific field is invalid AND the amount is wrong: the amount guard
            // is evaluated first (FatouratiRequestMapper.cs:105), so its message is the one raised.
            var payment = FatouratiCharacterizationData.NewPayment(totalAmount: 1000m);
            var input = FatouratiCharacterizationData.NewStatusInput(
                montantTotalTTC: 999m,
                codeAutorisation: null,
                empreintPaiement: null,
                merchantBadge: "7");

            var ex = Should.Throw<UserFriendlyException>(
                () => FatouratiRequestMapper.ToSetAnnulationRequest(payment, input));

            ex.Message.ShouldStartWith("Amount mismatch: Payment total (");
        }

        #endregion

        #region AMOUNT-GUARD — shared by confirmation and annulation

        [Fact]
        public void Characterization_AmountGuard_ZeroMontantTotalTTC_IsRejectedAsMissing()
        {
            // Consequence recorded as-is: a legitimate zero-amount payment can never be confirmed,
            // because `input.MontantTotalTTC == default` is treated as "not supplied".
            var payment = FatouratiCharacterizationData.NewPayment(totalAmount: 0m);
            var input = FatouratiCharacterizationData.NewStatusInput(montantTotalTTC: 0m);
            var pdv = FatouratiCharacterizationData.NewPdv();

            var ex = Should.Throw<UserFriendlyException>(
                () => FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv));

            ex.Message.ShouldBe("MontantTotalTTC is required in the input");
        }

        [Fact]
        public void Characterization_AmountGuard_Mismatch_FormatsBothAmountsWithTheAmbientCultureCurrency()
        {
            var payment = FatouratiCharacterizationData.NewPayment(totalAmount: 1000m);
            var input = FatouratiCharacterizationData.NewStatusInput(montantTotalTTC: 999m);
            var pdv = FatouratiCharacterizationData.NewPdv();

            var ex = Should.Throw<UserFriendlyException>(
                () => FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv));

            // `:C` under the AMBIENT culture — the exception text is culture-dependent today.
            ex.Message.ShouldBe(
                $"Amount mismatch: Payment total ({1000m:C}) does not match input amount ({999m:C})");
            ex.Message.ShouldContain(1000m.ToString("C", CultureInfo.CurrentCulture));
            ex.Message.ShouldContain(999m.ToString("C", CultureInfo.CurrentCulture));
        }

        #endregion

        #region PUSH — MapPaymentToFatouratiRequest

        [Fact]
        public void Characterization_MapPaymentToFatouratiRequest_CarriesThePdvDerivedOperatorCodeIntoAquereurId()
        {
            // The PUSH flow (InitiatePaymentAsync) derives OperatorCode from pdv.ParentActorId, so the
            // Payment it builds already holds the SAFE value; the mapper just forwards it.
            var payment = FatouratiCharacterizationData.NewPayment(
                operatorCode: "789",
                transactionRef: "TOK-1",
                totalAmount: 200m);

            var request = FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment);

            request.AquereurID.ShouldBe("789");
            request.TypeCanal.ShouldBe("9");
            request.ModeID.ShouldBe("1");
            request.CanalID.ShouldBe("PDV001");
            request.CreancierID.ShouldBe("0001");
            request.CreanceID.ShouldBe("01");
            request.RefTxSysPmt.ShouldBe("");
            request.RefTxFatourati.ShouldBe("");
            request.Outlet.ShouldBe("STORE001");
            request.Location.ShouldBe("STORE001");

            request.CreancierVals.Count.ShouldBe(2);
            request.CreancierVals[0].NomChamp.ShouldBe("token");
            request.CreancierVals[0].ValeurChamp.ShouldBe("TOK-1");
            request.CreancierVals[1].NomChamp.ShouldBe("amount");
            request.CreancierVals[1].ValeurChamp.ShouldBe("200");
        }

        [Fact]
        public void Characterization_MapPaymentToFatouratiRequest_DateServeurIsUtcNowInFatouratiFormat()
        {
            var payment = FatouratiCharacterizationData.NewPayment();

            var request = FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment);

            request.DateServeur.Length.ShouldBe(14);
            DateTime.TryParseExact(
                request.DateServeur,
                "yyyyMMddHHmmss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out _).ShouldBeTrue();
        }

        [Theory]
        // The `amount` CreancierVal is built with a bare decimal.ToString() — NO format string and
        // NO InvariantCulture — so the DECIMAL SCALE loaded from the DB changes the MAC input.
        [InlineData("200", "200")]
        [InlineData("200.00", "200.00")]
        [InlineData("200.500", "200.500")]
        public void Characterization_MapPaymentToFatouratiRequest_AmountCreancierVal_PreservesDecimalScale(
            string totalAmountLiteral,
            string expectedValeurChamp)
        {
            var totalAmount = decimal.Parse(totalAmountLiteral, CultureInfo.InvariantCulture);
            var payment = FatouratiCharacterizationData.NewPayment(totalAmount: totalAmount);

            var request = FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment);

            request.CreancierVals[1].NomChamp.ShouldBe("amount");
            request.CreancierVals[1].ValeurChamp.ShouldBe(expectedValeurChamp);
        }

        [Fact]
        public void Characterization_MapPaymentToFatouratiRequest_NullTransactionRefAndStore_BecomeEmptyStrings()
        {
            var payment = FatouratiCharacterizationData.NewPayment(
                transactionRef: null,
                store: null,
                pdvCode: null,
                creancierId: null,
                creanceId: null);

            var request = FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment);

            request.CanalID.ShouldBe("");
            request.CreancierID.ShouldBe("");
            request.CreanceID.ShouldBe("");
            request.Outlet.ShouldBe("");
            request.Location.ShouldBe("");
            request.CreancierVals[0].ValeurChamp.ShouldBe("");
        }

        #endregion

        #region EXTRACTIVE — MapImpayesToFatouratiRequest (the /impayes consultation proxy)

        [Fact]
        public void MapImpayesToFatouratiRequest_TakesTheAquereurIdFromTheCaller_AndIgnoresTheRequestBody()
        {
            // EPIC 1 / S1.2 — DELIBERATE CHANGE. This test used to be
            // Characterization_MapImpayesToFatouratiRequest_RecordsKnownDefect_ClientOperatorCodeBecomesAquereurId
            // and asserted AquereurID == source.OperatorCode ("987"), recording that the client's string
            // reached the wire and chose the MAC signing secret.
            //
            // The mapper can no longer read that field: the merchant identity is a required argument the
            // app service supplies from the DERIVED operator (ADR-006). The body still carries the
            // deprecated "987" here and it must NOT come out the other side.
            var source = new GetFatouratiImpayesRequest
            {
#pragma warning disable CS0618 // the deprecated field is set on purpose: it must be ignored
                OperatorCode = "987",
#pragma warning restore CS0618
                TypeCanal = null,
                PaymentMode = "1",
                TerminalCode = "TRM-1",
                PdvCode = "PDV001",
                BillerCode = "0001",
                BillCode = "01",
                RefTxSysPmt = null,
                RefTxFatourati = null,
                Outlet = null,
                CreancierVals = null!,
                Params = null
            };

            var request = FatouratiRequestMapper.MapImpayesToFatouratiRequest(source, aquereurId: "789");

            request.AquereurID.ShouldBe("789");
            request.AquereurID.ShouldNotBe("987");
            request.TypeCanal.ShouldBe("9");
            request.ModeID.ShouldBe("1");
            request.CanalID.ShouldBe("PDV001");
            request.Location.ShouldBe("PDV001");
            request.CreancierID.ShouldBe("0001");
            request.CreanceID.ShouldBe("01");
            request.RefTxSysPmt.ShouldBe("");
            request.RefTxFatourati.ShouldBe("");
            request.Outlet.ShouldBe("");
            request.CreancierVals.ShouldBeEmpty();
            request.Params.ShouldBeEmpty();

            request.DateServeur.Length.ShouldBe(14);
            DateTime.TryParseExact(
                request.DateServeur,
                "yyyyMMddHHmmss",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out _).ShouldBeTrue();
        }

        [Fact]
        public void Characterization_MapImpayesToFatouratiRequest_IsTheOnlyMapperThatHonoursAClientTypeCanal()
        {
            var source = NewImpayesSource(typeCanal: "3");

            FatouratiRequestMapper.MapImpayesToFatouratiRequest(source, DerivedAquereurId).TypeCanal.ShouldBe("3");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Characterization_MapImpayesToFatouratiRequest_BlankTypeCanal_DefaultsToNine(string? typeCanal)
        {
            var source = NewImpayesSource(typeCanal: typeCanal);

            FatouratiRequestMapper.MapImpayesToFatouratiRequest(source, DerivedAquereurId).TypeCanal.ShouldBe("9");
        }

        [Fact]
        public void Characterization_MapImpayesToFatouratiRequest_CopiesCreancierValsAndParams()
        {
            var source = NewImpayesSource();
            source.CreancierVals = new List<CreancierVal>
            {
                new CreancierVal { NomChamp = "token", ValeurChamp = "TOK-1" }
            };
            source.Params = new List<Param>
            {
                new Param { NomChamp = "p1", ValeurChamp = "v1" }
            };

            var request = FatouratiRequestMapper.MapImpayesToFatouratiRequest(source, DerivedAquereurId);

            request.CreancierVals.Count.ShouldBe(1);
            request.CreancierVals[0].NomChamp.ShouldBe("token");
            request.CreancierVals[0].ValeurChamp.ShouldBe("TOK-1");
            request.Params.Count.ShouldBe(1);
            request.Params[0].NomChamp.ShouldBe("p1");
            request.Params[0].ValeurChamp.ShouldBe("v1");
        }

        #endregion

        #region NULL-OPERATOR — the four assignment sites disagree

        [Fact]
        public void Characterization_NullOperatorCode_MapPaymentToFatouratiRequest_CoalescesToEmptyString()
        {
            var payment = FatouratiCharacterizationData.NewPayment(operatorCode: null);

            FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment).AquereurID.ShouldBe("");
        }

        [Fact]
        public void Characterization_NullOperatorCode_ToSetConfirmationRequest_PassesNullThrough()
        {
            var payment = FatouratiCharacterizationData.NewPayment(operatorCode: null);
            var input = FatouratiCharacterizationData.NewStatusInput();
            var pdv = FatouratiCharacterizationData.NewPdv();

            FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv).AquereurID.ShouldBeNull();
        }

        [Fact]
        public void Characterization_NullOperatorCode_ToSetAnnulationRequest_PassesNullThrough()
        {
            var payment = FatouratiCharacterizationData.NewPayment(operatorCode: null);
            var input = FatouratiCharacterizationData.NewStatusInput();

            FatouratiRequestMapper.ToSetAnnulationRequest(payment, input).AquereurID.ShouldBeNull();
        }

        [Fact]
        public void Characterization_NullAquereurId_MapImpayesToFatouratiRequest_PassesNullThrough()
        {
            // EPIC 1 / S1.2 — DELIBERATE CHANGE. Was Characterization_NullOperatorCode_MapImpayes...:
            // it nulled source.OperatorCode and asserted the null reached AquereurID. The mapper no
            // longer reads that field, so the same statement is now made about the value the CALLER
            // supplies — the mapper still coalesces nothing, unlike MapPaymentToFatouratiRequest.
            var source = NewImpayesSource();

            FatouratiRequestMapper.MapImpayesToFatouratiRequest(source, aquereurId: null!).AquereurID.ShouldBeNull();
        }

        #endregion

        #region MODEID — the shared PaymentMethodCodeMapper is the only source (ADR-002)

        [Theory]
        [InlineData(PaymentMethodCodes.CARD, "1")]      // internal CARD  -> Fatourati "1"
        [InlineData(PaymentMethodCodes.CASH, "2")]      // internal CASH  -> Fatourati "2"  (deliberate inversion)
        [InlineData(PaymentMethodCodes.CHEQUE, "4")]    // internal CHEQUE-> Fatourati "4"
        public void ModeId_IsTheWireCode_AndInternalPaymentMethodIsTheInternalCode_InAllThreePaymentBasedMappers(
            string paymentMethod, string expectedModeId)
        {
            var payment = FatouratiCharacterizationData.NewPayment(paymentMethod: paymentMethod);
            var input = FatouratiCharacterizationData.NewStatusInput();
            var pdv = FatouratiCharacterizationData.NewPdv();

            var requests = new FatouratiBaseRequest[]
            {
                FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment),
                FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv),
                FatouratiRequestMapper.ToSetAnnulationRequest(payment, input),
            };

            foreach (var request in requests)
            {
                request.ModeID.ShouldBe(expectedModeId);              // what Fatourati reads and what is hashed
                request.InternalPaymentMethod.ShouldBe(paymentMethod); // what selects the key
            }
        }

        [Theory]
        [InlineData(PaymentMethodCodes.FATOURATI)] // QR never goes to the Fatourati SOAP API
        [InlineData("X")]
        [InlineData("")]
        [InlineData(null)]
        public void UnsupportedMethod_FailsLoud_InAllThreePaymentBasedMappers_NeverAnEmptyModeId(string? paymentMethod)
        {
            // Before ADR-002 these four produced ModeID "" and travelled to Fatourati as an empty <modeID>,
            // to come back as a MAC refusal with no pointer to the cause.
            var payment = FatouratiCharacterizationData.NewPayment(paymentMethod: paymentMethod);
            var input = FatouratiCharacterizationData.NewStatusInput();
            var pdv = FatouratiCharacterizationData.NewPdv();

            Should.Throw<UnsupportedPaymentMethodException>(() => FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment))
                .Code.ShouldBe(PaymentErrorCodes.PAYMENT_UNSUPPORTED_PAYMENT_METHOD);
            Should.Throw<UnsupportedPaymentMethodException>(() => FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv))
                .Code.ShouldBe(PaymentErrorCodes.PAYMENT_UNSUPPORTED_PAYMENT_METHOD);
            Should.Throw<UnsupportedPaymentMethodException>(() => FatouratiRequestMapper.ToSetAnnulationRequest(payment, input))
                .Code.ShouldBe(PaymentErrorCodes.PAYMENT_UNSUPPORTED_PAYMENT_METHOD);
        }

        [Theory]
        [InlineData(PaymentMethodCodes.CARD, "1")]
        [InlineData(PaymentMethodCodes.CASH, "2")]
        [InlineData(PaymentMethodCodes.CHEQUE, "4")]
        public void MapImpayesToFatouratiRequest_TranslatesTheTpeInternalCode_AndKeepsItForTheKey(string tpeCode, string expectedModeId)
        {
            var target = FatouratiRequestMapper.MapImpayesToFatouratiRequest(NewImpayesSource(paymentMode: tpeCode), aquereurId: DerivedAquereurId);

            target.ModeID.ShouldBe(expectedModeId);
            target.InternalPaymentMethod.ShouldBe(tpeCode);
        }

        [Fact]
        public void MapImpayesToFatouratiRequest_RefusesTheQrMethod_DecisionQ2()
        {
            // The push flow never consults Fatourati for QR; an impayés call carrying 2 is a contract error.
            var ex = Should.Throw<UnsupportedPaymentMethodException>(
                () => FatouratiRequestMapper.MapImpayesToFatouratiRequest(NewImpayesSource(paymentMode: PaymentMethodCodes.FATOURATI), aquereurId: DerivedAquereurId));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_UNSUPPORTED_PAYMENT_METHOD);
            ex.Data["PaymentMethod"].ShouldBe(PaymentMethodCodes.FATOURATI);
        }

        #endregion

        #region TYPECANAL — always "9" for payment-based mappers

        [Fact]
        public void Characterization_DefaultPaymentChannelConstant_IsNine()
        {
            Payment.Payments.PaymentConsts.DefaultPaymentChannel.ShouldBe("9");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Characterization_BlankPaymentChannel_DefaultsToNineInAllThreePaymentBasedMappers(string? paymentChannel)
        {
            var payment = FatouratiCharacterizationData.NewPayment(paymentChannel: paymentChannel);
            var input = FatouratiCharacterizationData.NewStatusInput();
            var pdv = FatouratiCharacterizationData.NewPdv();

            FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment).TypeCanal.ShouldBe("9");
            FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv).TypeCanal.ShouldBe("9");
            FatouratiRequestMapper.ToSetAnnulationRequest(payment, input).TypeCanal.ShouldBe("9");
        }

        [Fact]
        public void Characterization_NonBlankPaymentChannel_IsForwarded()
        {
            // Reachable in principle, but unreachable via the three create flows: they all hardcode
            // paymentChannel: PaymentConsts.DefaultPaymentChannel, so CreatePaymentRequest.TypeCanal
            // — although [Required] — is discarded for every payment-based call.
            var payment = FatouratiCharacterizationData.NewPayment(paymentChannel: "4");

            FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment).TypeCanal.ShouldBe("4");
        }

        #endregion

        #region CROSS-FLOW INVARIANT

        [Theory]
        [InlineData("789")]
        [InlineData("987")]
        public void Characterization_CrossFlow_AquereurIdIsNeverRederivedFromThePdv_OnlyReadFromThePayment(string operatorCode)
        {
            // Whatever landed in Payment.OperatorCode at CREATE time is what signs every later call.
            // The PDV is present in the confirmation mapper's arguments and is used ONLY for the
            // receipt params — never to re-derive or cross-check AquereurID.
            var payment = FatouratiCharacterizationData.NewPayment(operatorCode: operatorCode);
            var input = FatouratiCharacterizationData.NewStatusInput();
            var pdv = FatouratiCharacterizationData.NewPdv();

            FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment).AquereurID.ShouldBe(operatorCode);
            FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv).AquereurID.ShouldBe(operatorCode);
            FatouratiRequestMapper.ToSetAnnulationRequest(payment, input).AquereurID.ShouldBe(operatorCode);
        }

        #endregion

        #region UNIMPLEMENTED entry points

        [Fact]
        public void Characterization_MapImpayesToPayment_ThrowsNotImplementedException()
        {
            Should.Throw<NotImplementedException>(
                () => FatouratiRequestMapper.MapImpayesToPayment(new CreatePaymentRequest()));
        }

        [Fact]
        public void Characterization_MapFromCreatePaymentRequestToCreateQrRequest_ThrowsNotSupportedException()
        {
            Should.Throw<NotSupportedException>(
                () => FatouratiRequestMapper.MapFromCreatePaymentRequestToCreateQrRequest(new CreatePaymentRequest()));
        }

        #endregion

        /// <summary>
        /// Stands in for the operator the app service derived from the terminal's PDV. Deliberately
        /// different from the "987" these sources still carry in the deprecated body field.
        /// </summary>
        private const string DerivedAquereurId = "789";

        private static GetFatouratiImpayesRequest NewImpayesSource(string? typeCanal = null, string paymentMode = PaymentMethodCodes.CARD)
        {
            return new GetFatouratiImpayesRequest
            {
#pragma warning disable CS0618 // the deprecated field is set on purpose: it must be ignored
                OperatorCode = "987",
#pragma warning restore CS0618
                TypeCanal = typeCanal,
                PaymentMode = paymentMode,
                TerminalCode = "TRM-1",
                PdvCode = "PDV001",
                BillerCode = "0001",
                BillCode = "01",
                CreancierVals = null!,
                Params = null
            };
        }
    }
}
