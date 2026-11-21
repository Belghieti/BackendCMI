// ---------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — S0.1 "the AquereurID oracle": WHERE the outbound merchant identity comes
// from, per real entry point on PaymentsAppService.
//
// AquereurID is the merchant identity Fatourati authenticates, and it also selects the secret that
// signs the call (FatouratiMacHelper resolves the key by the (AquereurID, TypeCanal, ModeID) triplet).
// So "which merchant code ends up in AquereurID" is not a mapping detail — it is the authorization
// decision.
//
// UPDATED BY EPIC 1. When this file was written the four write paths did NOT agree: only PUSH derived
// the merchant; EXTRACTIVE (both entry points) and DECLARATIVE copied the client's OperatorCode out of
// the request body after checking only that such an operator existed. Three tests recorded that as
// correct-for-today under the RecordsKnownDefect label. Epic 1 closed the hole — all four paths now
// resolve terminalCode -> PdvId -> PDV.ParentActorId -> Actor.Code (ADR-006) — so those three tests
// were rewritten to assert the corrected behaviour. Each carries a note naming what it asserted before.
//
//   PUSH        InitiatePaymentAsync      operator resolved from pdv.ParentActorId          DERIVED (always was)
//   EXTRACTIVE  GetFatouratiImpaysAsync   operator resolved from pdv.ParentActorId          DERIVED (S1.2)
//   EXTRACTIVE  CreatePaymentAsync        operator resolved from pdv.ParentActorId          DERIVED (S1.1)
//   DECLARATIVE DeclarePaymentAsync       operator resolved from pdv.ParentActorId          DERIVED (S1.3)
//   (production in services/payment/CMIBills.Payment/Services/Payments/PaymentsAppService.Extended.cs)
//
// Every test below drives the REAL app-service method end to end against the fake actor directory in
// FatouratiFlowCharacterizationBase, and asserts on the request the production code handed to the
// Fatourati client — plus the SOAP the production envelope builder produced from it, and the secret
// triplet the production MAC helper looked the signing key up by.
//
// The seeded PDV's parent operator is "789". No request in this file ever carries "789" as the value
// that should win: where it appears in an outbound call, production DERIVED it. "987" is the foreign
// merchant a caller names in the deprecated body field — it must never reach the wire.
// ---------------------------------------------------------------------------------------------

using System.Linq;
using System.Threading.Tasks;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.Payments;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class AquereurIdFlowDerivationCharacterizationTests : FatouratiFlowCharacterizationBase
    {
        // =========================================================================================
        // PUSH — InitiatePaymentAsync. The only flow that DERIVES the merchant identity.
        // =========================================================================================

        [Fact]
        public async Task Characterization_PushFlow_SignsAsThePdvsParentOperator_NotAsAnythingTheRequestCarried()
        {
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            // The request names the OTHER merchant. InitiatePaymentDto has no OperatorCode field at all;
            // MerchantCode is the only merchant-ish string a caller can push in, and it is a real,
            // resolvable operator code in the directory — just not this PDV's parent.
            var request = NewInitiateRequest(merchantCode: ForeignOperatorCode);

            var result = await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(request));

            // The directory says PDV001 belongs to operator "789"...
            var derivedOperatorCode = SeededParentOperatorCodeOf(PdvCode);
            derivedOperatorCode.ShouldBe(ParentOperatorCode);
            derivedOperatorCode.ShouldNotBe(request.MerchantCode);

            // ...and that is exactly who the outbound call is made as.
            var outbound = Fatourati.LastRequest;
            outbound.AquereurID.ShouldBe(derivedOperatorCode);
            outbound.CanalID.ShouldBe(PdvCode);

            // The signing key was looked up by the DERIVED merchant, not the requested one.
            SecretKeyLookups.ShouldHaveSingleItem();
            SecretKeyLookups[0].ShouldBe(new SecretKeyLookup(derivedOperatorCode, "9", "1"));

            // ... and the identity + signature really left together on the wire.
            OutboundSoap.ShouldHaveSingleItem();
            OutboundSoap[0].ShouldContain(
                $"<aquereurID xsi:type=\"soapenc:string\">{derivedOperatorCode}</aquereurID>");
            OutboundSoap[0].ShouldContain(
                $"<MAC xsi:type=\"xsd:base64Binary\">{outbound.MAC}</MAC>");

            // The stored row records both: the derived signer and the untrusted string the caller sent.
            var payment = await FindPaymentByReferenceAsync(result.PaymentReference);
            payment.ShouldNotBeNull();
            payment!.OperatorCode.ShouldBe(derivedOperatorCode);
            payment.MerchantCode.ShouldBe(ForeignOperatorCode);
        }

        [Fact]
        public async Task Characterization_PushFlow_ReParentingThePdv_MovesTheSigningIdentityWithIt()
        {
            // The mutation guard for the test above: change NOTHING in the request, change only which
            // operator owns the PDV in the directory, and the outbound merchant identity must follow.
            GivenPdvParentOperator(PdvCode, ForeignOperatorActor);
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            // Same request as the previous test — its MerchantCode is not what decides this.
            var request = NewInitiateRequest(merchantCode: ForeignOperatorCode);

            var result = await WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(request));

            var derivedOperatorCode = SeededParentOperatorCodeOf(PdvCode);
            derivedOperatorCode.ShouldBe(ForeignOperatorCode);
            derivedOperatorCode.ShouldNotBe(ParentOperatorCode);

            Fatourati.LastRequest.AquereurID.ShouldBe(derivedOperatorCode);
            SecretKeyLookups.ShouldHaveSingleItem();
            SecretKeyLookups[0].AquereurId.ShouldBe(derivedOperatorCode);

            var payment = await FindPaymentByReferenceAsync(result.PaymentReference);
            payment!.OperatorCode.ShouldBe(derivedOperatorCode);
        }

        [Fact]
        public async Task Characterization_PushFlow_SerialNumberMismatch_FailsClosedBeforeAnyFatouratiCall()
        {
            // PaymentsAppService.Extended.cs:212-217 — the terminal's registered serial number must equal
            // the one in the body. This runs BEFORE the Payment row is created, so a mismatch leaves no trace.
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            var request = NewInitiateRequest(serialNumber: "SN-SOMEONE-ELSES");

            var ex = await Should.ThrowAsync<BusinessException>(
                WithUnitOfWorkAsync(() => CreateFlowSut().InitiatePaymentAsync(request)));

            ex.Code.ShouldBe(PaymentErrorCodes.TERMINAL_SERIAL_NUMBER_MISMATCH);
            ex.Data["SerialNumber"].ShouldBe("SN-SOMEONE-ELSES");

            Fatourati.Requests.ShouldBeEmpty();
            SecretKeyLookups.ShouldBeEmpty();
            OutboundSoap.ShouldBeEmpty();
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        // -----------------------------------------------------------------------------------------
        // DELIBERATE CHANGE — D12. Re-recorded, not "fixed".
        //
        //   WAS: named ..._SerialNumberComparisonIgnoresCase_AndTheStoredValueIsTheBodys, and it
        //        asserted payment.SerialNumber == the lowercased string the CALLER sent.
        //   NOW: the registered serial is what is persisted. The comparison is still OrdinalIgnoreCase,
        //        so the request is still accepted — only what is written down changed.
        //   WHY: a stored field was caller-controlled. The guard proves the caller knows the box's
        //        serial; it does not make the caller's spelling of it the truth, and an audit trail that
        //        disagrees with the directory about the same piece of hardware is worse than useless.
        //        Nothing downstream breaks: NotifyPaymentStatusAsync compares the two with
        //        PaymentValidation.ValidateEquality, which is OrdinalIgnoreCase as well, so a device that
        //        keeps sending its own casing still matches its own payment.
        // -----------------------------------------------------------------------------------------
        [Fact]
        public async Task PushFlow_SerialNumberComparisonIgnoresCase_ButTheStoredValueIsTheRegisteredOne()
        {
            GivenModeEnabled(PaymentModeCodes.TPE_PUSH);
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));

            var lowercased = SerialNumber.ToLowerInvariant();
            lowercased.ShouldNotBe(SerialNumber);

            // Still accepted: the guard did not become case-sensitive.
            var result = await WithUnitOfWorkAsync(
                () => CreateFlowSut().InitiatePaymentAsync(NewInitiateRequest(serialNumber: lowercased)));

            Fatourati.Requests.Count.ShouldBe(1);

            var payment = await FindPaymentByReferenceAsync(result.PaymentReference);
            payment!.SerialNumber.ShouldBe(SerialNumber);
            payment.SerialNumber.ShouldNotBe(lowercased);
        }

        // =========================================================================================
        // EXTRACTIVE — GetFatouratiImpaysAsync. The impayés proxy signs with whatever the body says.
        // =========================================================================================

        [Fact]
        public async Task ExtractiveImpayesProxy_SignsAsThePdvsParentOperator_NotAsTheBodySuppliedOne()
        {
            // EPIC 1 / S1.2 — DELIBERATE CHANGE. This test was
            // Characterization_ExtractiveImpayesProxy_RecordsKnownDefect_TheBodySuppliedOperatorSignsTheCall
            // and asserted AquereurID == "987" (the body) and a secret lookup keyed by "987". The flow now
            // derives the merchant from the named terminal's PDV, so the same request signs as "789".
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            // Same PDV as the PUSH tests. Its parent is "789"; the body still says "987".
            // The body no longer carries a FOREIGN code here: a mismatch is refused outright on a
            // node that enforces it, and that refusal has its own tests. What this one is about is
            // the DERIVATION - with a well-formed request, the signer is still the PDV's parent and
            // never something the caller chose. The ShouldNotBe(ForeignOperatorCode) assertions
            // below still carry that meaning.
            var request = NewImpayesRequest();

            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                await WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(request));
            }

            var pdvParent = SeededParentOperatorCodeOf(request.PdvCode);
            pdvParent.ShouldBe(ParentOperatorCode);
            pdvParent.ShouldNotBe(ForeignOperatorCode);

            var outbound = Fatourati.LastRequest;
            outbound.CanalID.ShouldBe(request.PdvCode);
            outbound.AquereurID.ShouldBe(pdvParent);
            outbound.AquereurID.ShouldNotBe(ForeignOperatorCode);

            // And the secret that signed it is the DERIVED merchant's, not the requested one's.
            SecretKeyLookups.ShouldHaveSingleItem();
            SecretKeyLookups[0].ShouldBe(new SecretKeyLookup(pdvParent, "9", "1"));

            OutboundSoap.ShouldHaveSingleItem();
            OutboundSoap[0].ShouldContain(
                $"<aquereurID xsi:type=\"soapenc:string\">{pdvParent}</aquereurID>");
            OutboundSoap[0].ShouldNotContain(
                $"<aquereurID xsi:type=\"soapenc:string\">{ForeignOperatorCode}</aquereurID>");
        }

        [Fact]
        public async Task ExtractiveImpayesProxy_ReParentingThePdv_MovesTheSigningIdentityWithIt()
        {
            // EPIC 1 / S1.2. The mutation guard for the test above, and the replacement for
            // Characterization_ExtractiveImpayesProxy_UsesTheBodyOperatorEvenWhenItMatchesThePdvParent —
            // which existed to show the flow forwarded the body's value whatever it was. That statement is
            // no longer true, so the mirror case is now the PUSH one: change only who owns the PDV in the
            // directory, change nothing in the request, and the outbound merchant identity must follow.
            GivenPdvParentOperator(PdvCode, ForeignOperatorActor);
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            // The body still names "987" — but so does the directory now, for a completely different reason.
            // After the re-parenting above, the PDV's owner IS ForeignOperatorCode - the name
            // describes its relationship to the ORIGINAL parent, not a bad value. Sending the
            // old owner would now be a genuine mismatch and be refused, which would test the
            // refusal rather than the re-parenting this test is about.
            var request = NewImpayesRequest(operatorCode: ForeignOperatorCode);

            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                await WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(request));
            }

            var pdvParent = SeededParentOperatorCodeOf(request.PdvCode);
            pdvParent.ShouldBe(ForeignOperatorCode);
            pdvParent.ShouldNotBe(ParentOperatorCode);

            Fatourati.LastRequest.AquereurID.ShouldBe(pdvParent);
            SecretKeyLookups.ShouldHaveSingleItem();
            SecretKeyLookups[0].AquereurId.ShouldBe(pdvParent);
        }

        [Fact]
        public async Task ExtractiveImpayesProxy_DeprecatedOperatorCodeMismatch_IsLoggedWithBothValues()
        {
            // S1.4. The disagreement is ALWAYS logged with both values - that log is the evidence the
            // removal release is taken on - and whether it is also REFUSED is a per-node switch.
            //
            // This test used to assert "and the call still goes out", which was the warn-only shape
            // encoded as a contract. It went red the moment the switch was turned on, for the right
            // behaviour. What actually has to hold on every node is the LOG; the outbound call is
            // asserted only on a node that does not refuse.
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            var refuses = bool.TryParse(
                ServiceProvider.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>()
                    .GetSection(PaymentsAppService.RejectOperatorCodeMismatchConfigKey).Value,
                out var r) && r;

            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                var act = () => WithUnitOfWorkAsync(
                    () => CreateFlowSut().GetFatouratiImpaysAsync(NewImpayesRequest(operatorCode: ForeignOperatorCode)));

                if (refuses)
                {
                    (await Should.ThrowAsync<BusinessException>(act))
                        .Code.ShouldBe(PaymentErrorCodes.PAYMENT_OPERATOR_CODE_MISMATCH);
                }
                else
                {
                    await act();
                }
            }

            var mismatch = AppServiceLogs
                .Where(l => l.Level == LogLevel.Warning && l.Message.Contains("E1/S1.4"))
                .ShouldHaveSingleItem();
            mismatch.Message.ShouldContain(ForeignOperatorCode);   // what the body sent
            mismatch.Message.ShouldContain(ParentOperatorCode);    // what the terminal's PDV resolves to
            mismatch.Message.ShouldContain(TerminalCode);
            mismatch.Message.ShouldContain(PdvCode);

            if (!refuses)
            {
                // The derived operator is what goes on the wire - the body's value never decides.
                Fatourati.LastRequest.AquereurID.ShouldBe(ParentOperatorCode);
            }
        }

        [Fact]
        public async Task ExtractiveImpayesProxy_DeprecatedOperatorCodeAgreeingWithTheDerivedOne_LogsNothing()
        {
            // The counter has to mean something: agreement must be silent, or the release decision in
            // S1.4 reads noise as signal.
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                await WithUnitOfWorkAsync(
                    () => CreateFlowSut().GetFatouratiImpaysAsync(NewImpayesRequest(operatorCode: ParentOperatorCode)));
            }

            AppServiceLogs.ShouldNotContain(l => l.Message.Contains("E1/S1.4"));
            Fatourati.LastRequest.AquereurID.ShouldBe(ParentOperatorCode);
        }

        [Fact]
        public async Task ExtractiveImpayesProxy_TerminalThatDoesNotBelongToTheNamedPdv_IsRefusedBeforeAnythingIsSigned()
        {
            // S1.5. The triple (terminal, PDV, derived operator) must be one chain. Point the terminal at
            // a second PDV owned by the other merchant and the request names a pair that is not one.
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);
            GivenPdv(OtherPdvCode, OtherPdvActor, ForeignOperatorActor);
            GivenTerminalPdv(TerminalCode, OtherPdvActor);

            var ex = await Should.ThrowAsync<BusinessException>(
                WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(NewImpayesRequest())));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_ACTOR_HIERARCHY_INCONSISTENT);
            ex.Data["TerminalCode"].ShouldBe(TerminalCode);
            ex.Data["PdvCode"].ShouldBe(PdvCode);
            ex.Data["PdvActorId"].ShouldBe(PdvActor);
            ex.Data["TerminalPdvId"].ShouldBe(OtherPdvActor.ToString());

            Fatourati.Requests.ShouldBeEmpty();
            SecretKeyLookups.ShouldBeEmpty();
            OutboundSoap.ShouldBeEmpty();
        }

        [Fact]
        public async Task Characterization_ExtractiveImpayesProxy_WithNoCallerIdentity_IsDeniedBeforeAnythingIsSigned()
        {
            // Proof that the conditional-auth gate in this harness is the REAL AuthRequirementEnforcer
            // resolved from the container, not a permissive stand-in: drop the principal and the same
            // call is refused. It also pins that the refusal happens before any merchant secret is touched.
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);

            var ex = await Should.ThrowAsync<BusinessException>(
                WithUnitOfWorkAsync(() => CreateFlowSut().GetFatouratiImpaysAsync(NewImpayesRequest())));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED);
            Fatourati.Requests.ShouldBeEmpty();
            SecretKeyLookups.ShouldBeEmpty();
            OutboundSoap.ShouldBeEmpty();
        }

        // =========================================================================================
        // EXTRACTIVE — CreatePaymentAsync. No outbound call here; it PERSISTS the signing identity
        // that every later call on this payment will use.
        // =========================================================================================

        [Fact]
        public async Task ExtractiveCreate_PersistsThePdvsParentOperator_NotTheBodySuppliedOne()
        {
            // EPIC 1 / S1.1 — DELIBERATE CHANGE. This test was
            // Characterization_ExtractiveCreate_RecordsKnownDefect_PersistsTheBodySuppliedOperatorCode
            // and asserted Payment.OperatorCode == "987" (the body). CreatePaymentAsync now derives the
            // operator from the named terminal's PDV, so the same request banks "789".
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Extractive);

            // The body no longer carries a FOREIGN code here: a mismatch is refused outright on a
            // node that enforces it, and that refusal has its own tests. What this one is about is
            // the DERIVATION - with a well-formed request, the signer is still the PDV's parent and
            // never something the caller chose. The ShouldNotBe(ForeignOperatorCode) assertions
            // below still carry that meaning.
            var request = NewCreateRequest();

            PaymentCreateDto dto;
            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                dto = await WithUnitOfWorkAsync(() => CreateFlowSut().CreatePaymentAsync(request));
            }

            var pdvParent = SeededParentOperatorCodeOf(request.PdvCode);
            pdvParent.ShouldBe(ParentOperatorCode);
            pdvParent.ShouldNotBe(ForeignOperatorCode);

            var payment = await FindPaymentByReferenceAsync(dto.Reference);
            payment.ShouldNotBeNull();
            payment!.OperatorCode.ShouldBe(pdvParent);
            payment.OperatorCode.ShouldNotBe(ForeignOperatorCode);
            payment.PdvCode.ShouldBe(PdvCode);

            // Nothing was signed yet — the identity was only banked. It becomes the AquereurID on the very
            // next Fatourati call made for this payment, because that mapper reads Payment.OperatorCode.
            Fatourati.Requests.ShouldBeEmpty();
            FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment).AquereurID.ShouldBe(pdvParent);
        }

        [Fact]
        public async Task ExtractiveCreate_ReParentingThePdv_MovesTheBankedSigningIdentityWithIt()
        {
            // EPIC 1 / S1.1, mutation guard. Change only the directory, not the request.
            GivenPdvParentOperator(PdvCode, ForeignOperatorActor);
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Extractive);

            PaymentCreateDto dto;
            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                dto = await WithUnitOfWorkAsync(
            // After the re-parenting above, the PDV's owner IS ForeignOperatorCode - the name
            // describes its relationship to the ORIGINAL parent, not a bad value. Sending the
            // old owner would now be a genuine mismatch and be refused, which would test the
            // refusal rather than the re-parenting this test is about.
                    () => CreateFlowSut().CreatePaymentAsync(NewCreateRequest(operatorCode: ForeignOperatorCode)));
            }

            var pdvParent = SeededParentOperatorCodeOf(PdvCode);
            pdvParent.ShouldBe(ForeignOperatorCode);

            var payment = await FindPaymentByReferenceAsync(dto.Reference);
            payment!.OperatorCode.ShouldBe(pdvParent);
        }

        [Fact]
        public async Task ExtractiveCreate_TerminalThatDoesNotBelongToTheNamedPdv_IsRefusedAndPersistsNothing()
        {
            // S1.5 on the write path: an inconsistent triple must not leave a Payment row behind, because
            // that row is what every later Fatourati call for this reference signs as.
            GivenModeEnabled(PaymentModeCodes.EXTRACTIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Extractive);
            GivenPdv(OtherPdvCode, OtherPdvActor, ForeignOperatorActor);
            GivenTerminalPdv(TerminalCode, OtherPdvActor);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().CreatePaymentAsync(NewCreateRequest())));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_ACTOR_HIERARCHY_INCONSISTENT);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        // =========================================================================================
        // DECLARATIVE — DeclarePaymentAsync.
        // =========================================================================================

        [Fact]
        public async Task DeclarativeFlow_SignsAsThePdvsParentOperator_NotAsTheBodySuppliedOne()
        {
            // EPIC 1 / S1.3 — DELIBERATE CHANGE. This test was
            // Characterization_DeclarativeFlow_RecordsKnownDefect_TheBodySuppliedOperatorSignsTheCall
            // and asserted AquereurID == "987", a secret lookup keyed by "987" and Payment.OperatorCode
            // == "987". DeclarePaymentAsync now derives the operator from the named terminal's PDV.
            GivenModeEnabled(PaymentModeCodes.DECLARATIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Declarative);
            GivenAggregatorIssuesToken();

            // HasActorAccess is RETAINED but answers a different question — it never compares the operator
            // with the PDV (see HasActorAccessCharacterizationTests) — so allow it and watch the real check.
            ActorContextService.HasActorAccess(default, default, default).ReturnsForAnyArgs(true);

            // The body no longer carries a FOREIGN code here: a mismatch is refused outright on a
            // node that enforces it, and that refusal has its own tests. What this one is about is
            // the DERIVATION - with a well-formed request, the signer is still the PDV's parent and
            // never something the caller chose. The ShouldNotBe(ForeignOperatorCode) assertions
            // below still carry that meaning.
            var request = NewDeclareRequest();

            PaymentHistoryDto dto;
            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                dto = await WithUnitOfWorkAsync(() => CreateFlowSut().DeclarePaymentAsync(request));
            }

            var pdvParent = SeededParentOperatorCodeOf(request.PdvCode);
            pdvParent.ShouldBe(ParentOperatorCode);
            pdvParent.ShouldNotBe(ForeignOperatorCode);

            var outbound = Fatourati.LastRequest;
            outbound.CanalID.ShouldBe(request.PdvCode);
            outbound.AquereurID.ShouldBe(pdvParent);
            outbound.AquereurID.ShouldNotBe(ForeignOperatorCode);

            SecretKeyLookups.ShouldHaveSingleItem();
            SecretKeyLookups[0].ShouldBe(new SecretKeyLookup(pdvParent, "9", "1"));

            OutboundSoap.ShouldHaveSingleItem();
            OutboundSoap[0].ShouldContain(
                $"<aquereurID xsi:type=\"soapenc:string\">{pdvParent}</aquereurID>");
            OutboundSoap[0].ShouldNotContain(
                $"<aquereurID xsi:type=\"soapenc:string\">{ForeignOperatorCode}</aquereurID>");

            var payment = await FindPaymentByReferenceAsync(dto.Reference);
            payment.ShouldNotBeNull();
            payment!.OperatorCode.ShouldBe(pdvParent);
            payment.PaymentMode.ShouldBe(PaymentModeCodes.DECLARATIVE);
        }

        [Fact]
        public async Task DeclarativeFlow_ReParentingThePdv_MovesTheSigningIdentityWithIt()
        {
            // EPIC 1 / S1.3, mutation guard.
            GivenPdvParentOperator(PdvCode, ForeignOperatorActor);
            GivenModeEnabled(PaymentModeCodes.DECLARATIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Declarative);
            GivenAggregatorIssuesToken();
            ActorContextService.HasActorAccess(default, default, default).ReturnsForAnyArgs(true);

            PaymentHistoryDto dto;
            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                dto = await WithUnitOfWorkAsync(
                    // After the re-parenting above the PDV's owner IS ForeignOperatorCode; sending
                    // the old owner would be a genuine mismatch and be refused, testing the refusal
                    // instead of the re-parenting this test is about.
                    () => CreateFlowSut().DeclarePaymentAsync(NewDeclareRequest(operatorCode: ForeignOperatorCode)));
            }

            var pdvParent = SeededParentOperatorCodeOf(PdvCode);
            pdvParent.ShouldBe(ForeignOperatorCode);

            Fatourati.LastRequest.AquereurID.ShouldBe(pdvParent);
            SecretKeyLookups[0].AquereurId.ShouldBe(pdvParent);
            (await FindPaymentByReferenceAsync(dto.Reference))!.OperatorCode.ShouldBe(pdvParent);
        }

        [Fact]
        public async Task DeclarativeFlow_NoLongerGatesOnTheCallersOwnUserClaims()
        {
            // REPLACES DeclarativeFlow_StillConsultsHasActorAccess_WhichRemainsAbleToRefuseTheCaller.
            //
            // That test pinned a check this flow can no longer carry. HasActorAccess reads
            // assigned_actor_type / user_operators / user_pdvs / user_terminals — claims seeded from
            // UserActorAssignments for a BACK-OFFICE USER. The caller on this path is a TERMINAL: it
            // carries terminal_id and none of them, and ActorType has no zero member, so the switch
            // inside returned false for every terminal, every time. declare-payment answered 403 with a
            // zero-byte body to every TPE that reached it; reproduced on .132 on 2026-09-15 with SoftPOS
            // 18000023 / PDV 1800000003 / operator 789 before the call was removed.
            //
            // The old test passed only because the harness stubs the check. Against a real terminal
            // session it described a door that was always shut.
            //
            // So: stub it FALSE — which is what a real terminal produces — and assert the declaration
            // goes through anyway. This fails against the pre-2026-09-15 code and passes after.
            GivenModeEnabled(PaymentModeCodes.DECLARATIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Declarative);
            GivenAggregatorIssuesToken();
            ActorContextService.HasActorAccess(default, default, default).ReturnsForAnyArgs(false);

            PaymentHistoryDto dto;
            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                dto = await WithUnitOfWorkAsync(
                    () => CreateFlowSut().DeclarePaymentAsync(NewDeclareRequest()));
            }

            dto.ShouldNotBeNull();
            (await CountPaymentsAsync()).ShouldBe(1);

            // Not consulted at all — not merely tolerated when it answers false.
            ActorContextService.DidNotReceiveWithAnyArgs().HasActorAccess(default, default, default);
        }

        [Fact]
        public async Task DeclarativeFlow_StillRefusesATerminalThatMayNotSettle()
        {
            // The other half: dropping the user-claim check must not have opened the path. The
            // terminal-aware gate (EnsureTerminalMaySettleForCaller, E6/S6.2 + S6.1) is what actually
            // belongs here, and it still refuses — the sibling test below covers the PDV-mismatch case,
            // this one covers the mode not being enabled for the actor at all.
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Declarative);
            GivenAggregatorIssuesToken();
            ActorContextService.HasActorAccess(default, default, default).ReturnsForAnyArgs(true);
            // DECLARATIVE deliberately NOT enabled for this actor.

            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().DeclarePaymentAsync(NewDeclareRequest())));
            }

            Fatourati.Requests.ShouldBeEmpty();
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task DeclarativeFlow_TerminalThatDoesNotBelongToTheNamedPdv_IsRefusedBeforeAnyTokenIsIssued()
        {
            // S1.5 on the declarative path.
            GivenModeEnabled(PaymentModeCodes.DECLARATIVE);
            GivenMethodEnabled(PaymentMethodCodes.CARD, PaymentFlowType.Declarative);
            GivenAggregatorIssuesToken();
            ActorContextService.HasActorAccess(default, default, default).ReturnsForAnyArgs(true);
            GivenPdv(OtherPdvCode, OtherPdvActor, ForeignOperatorActor);
            GivenTerminalPdv(TerminalCode, OtherPdvActor);

            BusinessException ex;
            using (AsCaller(AuthenticatedTerminalOperator()))
            {
                ex = await Should.ThrowAsync<BusinessException>(
                    WithUnitOfWorkAsync(() => CreateFlowSut().DeclarePaymentAsync(NewDeclareRequest())));
            }

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_ACTOR_HIERARCHY_INCONSISTENT);
            Fatourati.Requests.ShouldBeEmpty();
            SecretKeyLookups.ShouldBeEmpty();
            (await CountPaymentsAsync()).ShouldBe(0);
        }
    }
}
