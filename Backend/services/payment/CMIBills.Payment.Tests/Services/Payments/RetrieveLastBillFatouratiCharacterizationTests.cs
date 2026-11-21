// ---------------------------------------------------------------------------------------------
// S0.5 — CHARACTERIZATION of PaymentsAppService.RetrieveLastBillFatouratiAsync
// (PaymentsAppService.Extended.cs:1195-1414).
//
// These tests describe the behaviour of the CURRENT code and are expected to be GREEN. A failure
// means either a real regression or a deliberate change that must be reviewed and re-recorded here.
//
// The headline fact this file pins down: despite the name, this endpoint does NOT read a bill for
// the terminal out of the database. It calls the external aggregator and CREATES a brand-new Payment
// row from the response. The only thing the terminal_id claim contributes to the stored row is
// Payment.TerminalId; TerminalRef / PdvCode / amount / QR all come from the aggregator DTO and
// OperatorCode from the resolved operator.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using Volo.Abp;
using Volo.Abp.Authorization;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Payments
{
    public class RetrieveLastBillFatouratiCharacterizationTests : TerminalKeyedReadCharacterizationBase
    {
        private static readonly Guid Terminal = Guid.Parse("44444444-4444-4444-4444-444444444444");
        private static readonly Guid PdvActor = Guid.Parse("55555555-5555-5555-5555-555555555555");
        private static readonly Guid OperatorActor = Guid.Parse("66666666-6666-6666-6666-666666666666");
        private static readonly Guid PdvId = Guid.Parse("77777777-7777-7777-7777-777777777777");

        private static LastTokenResponseDto LastToken(
            string? paymentMethod = "QR_CODE_FATOURATI",
            string? paymentMode = null,
            string qrCode = ValidQrCode)
        {
            return new LastTokenResponseDto
            {
                TerminalId = "TERM001",
                PdvCode = "PDVX",
                TokenRef = "TOK-1",
                TotalAmount = 1234.50m,
                Currency = "504",
                PaymentMethod = paymentMethod!,
                QrCode = qrCode,
                MerchantCode = "MERCH001",
                MerchantLabel = "Merchant Label",
                Store = "STORE001",
                CashierId = "C1",
                OrderId = "O1",
                CreancierId = "CRED001",
                CreanceId = "CREANCE001",
                SerialNumber = "SN-1",
                PaymentMode = paymentMode!
            };
        }

        /// <summary>Terminal + PDV + operator all resolve; the aggregator answers with <paramref name="lastToken"/>.</summary>
        private void GivenAResolvableTerminalAnd(LastTokenResponseDto? lastToken, string externalTerminalId = "12345")
        {
            GiveCallerTerminalClaim(Terminal);
            GivenTerminal(TerminalResponse(Terminal, PdvId.ToString(), externalTerminalId));
            GivenPdvById(PdvResponse(PdvActor, OperatorActor));
            GivenOperatorByActorId(OperatorResponse(OperatorActor));
            AggregatorFatouratiClient
                .GetLastTokenAsync(Arg.Any<string>(), Arg.Any<long>(), Arg.Any<string>())
                .Returns(lastToken!);
        }

        // -----------------------------------------------------------------------------------------
        // Happy path — a NEW payment is created from the aggregator response
        // -----------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_RetrieveLastBill_CreatesANewPaymentFromTheAggregatorResponse()
        {
            GivenAResolvableTerminalAnd(LastToken());
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.FATOURATI));

            (await CountPaymentsAsync()).ShouldBe(0); // nothing to "retrieve" from the DB

            var dto = await WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync());

            dto.ShouldNotBeNull();
            dto.Id.ShouldNotBe(Guid.Empty);
            dto.Reference.ShouldBe("REF_" + dto.Id);
            dto.TerminalId.ShouldBe(Terminal);                 // from the CLAIM
            dto.TerminalRef.ShouldBe("TERM001");               // from the aggregator string
            dto.PdvCode.ShouldBe("PDVX");                      // the AGGREGATOR's PdvCode, not pdvResponse.ActorCode
            dto.TransactionRef.ShouldBe("TOK-1");
            dto.TotalAmount.ShouldBe(1234.50m);
            dto.Currency.ShouldBe("504");
            dto.PaymentMethod.ShouldBe(PaymentMethodCodes.FATOURATI);
            dto.PaymentMode.ShouldBe(PaymentModeCodes.TPE_PUSH);
            dto.PaymentStatus.ShouldBe(PaymentStatus.PushedWaitingFatourati);
            dto.Store.ShouldBe("STORE001");
            dto.CashierId.ShouldBe("C1");
            dto.OrderId.ShouldBe("O1");
            dto.CreancierId.ShouldBe("CRED001");
            dto.CreanceId.ShouldBe("CREANCE001");
            dto.QrCode.ShouldBe(ValidQrCode);

            // Fields the DTO cannot express, read back off the persisted entity.
            (await CountPaymentsAsync()).ShouldBe(1);
            var entity = await ReadPaymentAsync(dto.Id);
            entity.OperatorCode.ShouldBe("OP001");             // from the resolved operator
            entity.MerchantCode.ShouldBe("MERCH001");          // from the aggregator
            entity.SerialNumber.ShouldBe("SN-1");
            entity.PaymentChannel.ShouldBe(PaymentConsts.DefaultPaymentChannel);
            entity.PaymentChannel.ShouldBe("9");
        }

        [Fact]
        public async Task Characterization_RetrieveLastBill_CallsTheAggregatorWithPdvActorCodeParsedExternalTerminalIdAndSerial()
        {
            GivenAResolvableTerminalAnd(LastToken());
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.FATOURATI));

            await WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync());

            // The PDV argument is the RESOLVED PDV's ActorCode (not the terminal's, not the aggregator's
            // PdvCode) and the terminal argument is the long-parsed ExternalTerminalId, not the GUID.
            await AggregatorFatouratiClient.Received(1).GetLastTokenAsync("PDV001", 12345L, "SN-1");
        }

        [Fact]
        public async Task Characterization_RetrieveLastBill_NoAggregatorMethodAndSeveralEnabled_ParksThePaymentInWaitingMethodSelection()
        {
            GivenAResolvableTerminalAnd(LastToken(paymentMethod: null));
            GivenEnabledPushMethods(
                NewPaymentMethod(PaymentMethodCodes.CARD),
                NewPaymentMethod(PaymentMethodCodes.FATOURATI));

            var dto = await WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync());

            dto.PaymentStatus.ShouldBe(PaymentStatus.WaitingMethodSelection);
            dto.PaymentMethod.ShouldBeNull();
            dto.TerminalId.ShouldBe(Terminal);
            dto.TerminalRef.ShouldBe("TERM001");
            dto.PdvCode.ShouldBe("PDVX");

            // No Fatourati HTTP call is made on this branch.
            await FatouratiClient.DidNotReceiveWithAnyArgs().GetPaymentDetailsAsync(default!);

            var entity = await ReadPaymentAsync(dto.Id);
            entity.PaymentStatus.ShouldBe(PaymentStatus.WaitingMethodSelection);
            entity.PaymentMethod.ShouldBeNull();
        }

        [Fact]
        public async Task Characterization_RetrieveLastBill_NoAggregatorMethodAndExactlyOneEnabled_AutoSelectsIt()
        {
            GivenAResolvableTerminalAnd(LastToken(paymentMethod: null));
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.FATOURATI));

            var dto = await WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync());

            dto.PaymentMethod.ShouldBe(PaymentMethodCodes.FATOURATI);
            dto.PaymentStatus.ShouldBe(PaymentStatus.PushedWaitingFatourati);
        }

        [Fact]
        public async Task Characterization_RetrieveLastBill_AggregatorPaymentModeOverridesTheTpePushDefault()
        {
            GivenAResolvableTerminalAnd(LastToken(paymentMode: PaymentModeCodes.EXTRACTIVE));
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.FATOURATI));

            var dto = await WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync());

            dto.PaymentMode.ShouldBe(PaymentModeCodes.EXTRACTIVE);
        }

        // -----------------------------------------------------------------------------------------
        // Claim validation
        // -----------------------------------------------------------------------------------------

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("not-a-guid")]
        public async Task Characterization_RetrieveLastBill_MissingOrUnparseableTerminalClaim_ThrowsLocalizedAuthorizationError(string? claim)
        {
            GiveCallerTerminalClaim(claim);

            var ex = await Should.ThrowAsync<AbpAuthorizationException>(
                () => WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync()));

            ex.Message.ShouldBe(Localized("Exception:Payment:UserNotAutorize"));
            ex.Code.ShouldBeNull();

            // Nothing downstream is touched.
            await AggregatorFatouratiClient.DidNotReceiveWithAnyArgs().GetLastTokenAsync(default!, default, default);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        // -----------------------------------------------------------------------------------------
        // DELIBERATE CHANGE — D9. Re-recorded, not "fixed".
        //
        //   WAS: named ..._ThrowsArgumentExceptionNotAnAuthError. Guid.TryParse succeeds on the all-zeros
        //        GUID, so the auth guard was passed and the REAL POSAuthenticationService threw
        //        ArgumentException("Terminal ID cannot be empty") — a 500-class error for what is an
        //        unusable session.
        //   NOW: the same claim is refused by the auth guard, exactly like a blank or malformed one.
        //   WHY: the same single claim reader that closed the history escape hatch (D9/D10) serves this
        //        endpoint, so an id that names no terminal is refused once, in one place, for all three.
        // -----------------------------------------------------------------------------------------
        [Fact]
        public async Task RetrieveLastBill_AllZerosTerminalClaim_IsAnAuthErrorLikeEveryOtherUnusableClaim()
        {
            GiveCallerTerminalClaim(Guid.Empty.ToString());

            var ex = await Should.ThrowAsync<AbpAuthorizationException>(
                () => WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync()));

            ex.Message.ShouldBe(Localized("Exception:Payment:UserNotAutorize"));
            ex.Code.ShouldBeNull();

            // Refused before the directory is touched and before anything is banked.
            PosAuthGrpcClient.ReceivedCalls().ShouldBeEmpty();
            await AggregatorFatouratiClient.DidNotReceiveWithAnyArgs().GetLastTokenAsync(default!, default, default);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        // -----------------------------------------------------------------------------------------
        // Resolution failures — all before any Payment row exists
        // -----------------------------------------------------------------------------------------

        // -----------------------------------------------------------------------------------------
        // DELIBERATE CHANGE — D11. Re-recorded, not "fixed".
        //
        //   WAS: an unparseable PdvId and a PdvId that names no PDV both threw PAYMENT_INVALID_PDV_ID
        //        with the message "Invalid PDV code." and Data["TerminalPdvId"] — identical code,
        //        identical message, identical Data key. The two are indistinguishable to a caller, and
        //        the pairing was recorded by ..._UnknownPdv_ThrowsTheSameCodeAndDataKeyAsAnUnparseablePdvId.
        //   NOW: unparseable keeps PAYMENT_INVALID_PDV_ID with its OWN message; the missing PDV gets
        //        PAYMENT_TERMINAL_PDV_NOT_FOUND and a message that says so.
        //   WHY: they are different faults with different fixes — repair the terminal row, or find out
        //        where the PDV went — and the message pointed at neither of them.
        // -----------------------------------------------------------------------------------------
        [Theory]
        [InlineData("not-a-guid")]
        public async Task RetrieveLastBill_TerminalPdvIdIsNotAGuid_ThrowsInvalidPdvIdWithAMessageAboutTheIdentifier(string pdvId)
        {
            GiveCallerTerminalClaim(Terminal);
            GivenTerminal(TerminalResponse(Terminal, pdvId));

            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync()));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_INVALID_PDV_ID);
            ex.Message.ShouldBe(Localized("Exception:Payment:InvalidPdvId"));
            ex.Message.ShouldNotBe(Localized("Exception:Payment:InvalidPdv"));
            ex.Data["TerminalPdvId"].ShouldBe(pdvId);

            // GetPdvByIdAsync is never called.
            MerchantConfigGrpcClient.ReceivedCalls().ShouldBeEmpty();
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        // -----------------------------------------------------------------------------------------
        // DELIBERATE CHANGE — E8/S8.2. Re-recorded, not "fixed".
        //
        //   WAS: this case was the [InlineData("")] row of the Theory above. A terminal whose PdvId was
        //        BLANK got PAYMENT_INVALID_PDV_ID with Data["TerminalPdvId"] == "", i.e. it was reported
        //        as a broken merchant hierarchy.
        //   NOW: PAYMENT_TERMINAL_IS_HOST, with Data { PaymentMode, TerminalCode, TerminalId }.
        //   WHY: after E2/E3 a blank PdvId with no ParentTerminalId is not a broken row — it is the
        //        DERIVED definition of a HOST (ADR-008). A box is hardware; it bills for nobody and has
        //        no last bill to pull. Answering "your PDV is invalid" told the operator to go and fix a
        //        PDV link that is correctly absent. The refusal now names the actual reason, and the way
        //        past it is to name a merchant: RetrieveLastBillFatouratiAsync(terminalCode).
        //
        // The unparseable-PdvId case above is UNCHANGED: a non-blank PdvId that will not parse is not a
        // host by any reading, and still reports PAYMENT_INVALID_PDV_ID.
        // -----------------------------------------------------------------------------------------
        [Fact]
        public async Task RetrieveLastBill_OnAHostThatNamesNoMerchant_IsRefusedForBeingAHost()
        {
            GiveCallerTerminalClaim(Terminal);
            GivenTerminal(TerminalResponse(Terminal, pdvId: ""));   // blank PdvId + no parent == HOST

            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync()));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_IS_HOST);
            ex.Data["TerminalId"].ShouldBe(Terminal.ToString());
            ex.Data["PaymentMode"].ShouldBe(PaymentModeCodes.TPE_PUSH);

            // Refused before anything is resolved or banked — same as the code it replaces.
            MerchantConfigGrpcClient.ReceivedCalls().ShouldBeEmpty();
            await AggregatorFatouratiClient.DidNotReceiveWithAnyArgs().GetLastTokenAsync(default!, default, default);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task RetrieveLastBill_UnknownPdv_IsDistinguishableFromAnUnparseablePdvId()
        {
            GiveCallerTerminalClaim(Terminal);
            GivenTerminal(TerminalResponse(Terminal, PdvId.ToString()));
            GivenPdvById(null);

            var missing = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync()));

            missing.Code.ShouldBe(PaymentErrorCodes.PAYMENT_TERMINAL_PDV_NOT_FOUND);
            missing.Message.ShouldBe(Localized("Exception:Payment:TerminalPdvNotFound"));
            missing.Data["TerminalPdvId"].ShouldBe(PdvId);
            (await CountPaymentsAsync()).ShouldBe(0);

            // ...and the parse failure on the very same field answers with something else entirely.
            GivenTerminal(TerminalResponse(Terminal, "not-a-guid"));
            var unparseable = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync()));

            unparseable.Code.ShouldNotBe(missing.Code);
            unparseable.Message.ShouldNotBe(missing.Message);
        }

        [Theory]
        [InlineData("ABC")]
        [InlineData("")]
        public async Task RetrieveLastBill_NonNumericExternalTerminalId_SaysSoInsteadOfBlamingThePdv(string externalTerminalId)
        {
            // DELIBERATE CHANGE — D11. This case used to be recorded as
            // ..._ThrowsFormatCodeWithTheInvalidPdvMessage: the code named the external terminal id and
            // the message said "Invalid PDV code.", sending an operator to the wrong field on the wrong
            // row. The code is unchanged; the message now describes the fault the code names.
            GiveCallerTerminalClaim(Terminal);
            GivenTerminal(TerminalResponse(Terminal, PdvId.ToString(), externalTerminalId));
            GivenPdvById(PdvResponse(PdvActor, OperatorActor));

            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync()));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_INVALID_EXTERNAL_TERMINAL_ID_FORMAT);
            ex.Data["ExternalTerminalId"].ShouldBe(externalTerminalId);
            ex.Message.ShouldBe(Localized("Exception:Payment:InvalidExternalTerminalIdFormat"));
            ex.Message.ShouldNotBe(Localized("Exception:Payment:InvalidPdv"));

            await AggregatorFatouratiClient.DidNotReceiveWithAnyArgs().GetLastTokenAsync(default!, default, default);
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task Characterization_RetrieveLastBill_NullAggregatorResponse_ThrowsNoLastBillFoundWithTheClaimGuid()
        {
            GivenAResolvableTerminalAnd(null);

            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync()));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_NO_LAST_BILL_FOUND);
            ex.Message.ShouldBe(Localized("Exception:Payment:NoLastBillFound"));
            ex.Data["TerminalId"].ShouldBe(Terminal); // a Guid, not a string
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        [Fact]
        public async Task Characterization_RetrieveLastBill_UnresolvableOperator_ThrowsInvalidOperatorIdBeforeAnyRowIsBuilt()
        {
            GiveCallerTerminalClaim(Terminal);
            GivenTerminal(TerminalResponse(Terminal, PdvId.ToString()));
            GivenPdvById(PdvResponse(PdvActor, OperatorActor));
            GivenOperatorByActorId(null);
            AggregatorFatouratiClient
                .GetLastTokenAsync(Arg.Any<string>(), Arg.Any<long>(), Arg.Any<string>())
                .Returns(LastToken());

            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync()));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_INVALID_OPERATOR_ID);
            ex.Message.ShouldBe(Localized("Exception:Payment:InvalidOperator"));
            ex.Data["OperatorActorId"].ShouldBe(OperatorActor.ToString());

            // The entity is only constructed AFTER this check.
            (await CountPaymentsAsync()).ShouldBe(0);
        }

        // -----------------------------------------------------------------------------------------
        // Method-selection failures — the row is marked Failed and inserted BEFORE the throw
        // -----------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_RetrieveLastBill_NoEnabledMethods_MarksTheNewPaymentFailedThenThrows()
        {
            GivenAResolvableTerminalAnd(LastToken());
            GivenEnabledPushMethods(); // empty

            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync()));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_NO_METHODS_CONFIGURED);
            ex.Message.ShouldBe(Localized("Exception:Payment:NoMethodsConfigured"));
            ex.Data["TerminalId"].ShouldBe("TERM001"); // the aggregator STRING, not the claim GUID

            // CHANGED DELIBERATELY 2026-09-09 (pattern sweep, finding 2). This used to record the loss —
            // "the insert carries no autoSave and the throw abandons the unit of work, so the Failed row is
            // NOT committed" — and had to peek at the in-flight entity from inside the catch, because a row
            // that is never committed cannot be read any other way. The record exists to say a terminal
            // asked and could not be served, so losing it with the refusal made it worthless. It is now
            // written in its OWN committing unit of work and is simply read back afterwards.
            (await CountPaymentsAsync()).ShouldBe(1);

            // Read through the generic repository, NOT FindByTokenRefAndTerminalAsync: that one excludes
            // Failed rows by design (it looks for a payment still in flight), so it can never see this one.
            var persisted = await WithUnitOfWorkAsync(() => ServiceProvider
                .GetRequiredService<IRepository<Payment.Payments.Payment, Guid>>()
                .GetListAsync(x => x.TerminalRef == "TERM001"));

            persisted.Count.ShouldBe(1);
            persisted[0].PaymentStatus.ShouldBe(PaymentStatus.Failed);
        }

        /// <summary>
        /// The failure record survives the throw when the request's unit of work is explicitly transactional.
        ///
        /// <para>
        /// <b>What this does NOT prove, stated plainly.</b> I wrote it expecting it to tell the real fix (its
        /// own committing unit of work) apart from the fix that looks like it (<c>autoSave: true</c>, which
        /// writes inside the ambient transaction and is rolled back with it). It does not: swapping the
        /// production code back to <c>autoSave: true</c> leaves this test GREEN, because the SQLite test host
        /// does not give <c>IsTransactional</c> a rollback that reaches the row. On this host the two are
        /// indistinguishable, and no test here can separate them.
        /// </para>
        ///
        /// <para>
        /// So this asserts the behaviour that IS observable — the record exists after the refusal. The
        /// transaction dimension remains UNVERIFIED by any automated test here, and the honest place to say so
        /// is next to the test that looks like it covers it.
        /// </para>
        ///
        /// <para>
        /// <b>Attempted on PostgreSQL, 2026-09-09, and it did not reach the branch.</b> Driving
        /// <c>GET /api/payment/last-bill-fatourati</c> on dev <c>.132</c> answers
        /// <c>AGGREGATOR_TOKEN_NOT_FOUND</c> first: the aggregator holds no last token for the test terminal,
        /// so execution never gets as far as the enabled-methods check. Verifying it needs an environment where
        /// the aggregator returns a last token for a terminal whose hierarchy has no enabled PUSH method —
        /// CMI TEST with a prepared terminal, or a Postgres-backed integration host. Until then the fix rests
        /// on construction rather than observation: the write happens in a unit of work that commits before the
        /// exception is thrown, which is exactly what <c>WarnIfTheFailureRecordIsAtRisk</c> prescribes.
        /// </para>
        /// </summary>
        [Fact]
        public async Task RetrieveLastBill_TheFailureRecord_SurvivesTheRefusal()
        {
            GivenAResolvableTerminalAnd(LastToken());
            GivenEnabledPushMethods(); // empty -> PAYMENT_NO_METHODS_CONFIGURED

            await Should.ThrowAsync<BusinessException>(() => WithUnitOfWorkAsync(
                new AbpUnitOfWorkOptions { IsTransactional = true },
                () => CreateSut().RetrieveLastBillFatouratiAsync()));

            (await CountPaymentsAsync()).ShouldBe(1);
        }

        // -----------------------------------------------------------------------------------------
        // Card path — PreparePaymentWithMethodAsync goes out to Fatourati
        // -----------------------------------------------------------------------------------------

        [Fact]
        public async Task Characterization_RetrieveLastBill_CardMethodAndSilentFatourati_ThrowsACodeLessUserFriendlyException()
        {
            GivenAResolvableTerminalAnd(LastToken(paymentMethod: "PAYMENT_CARD"));
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));
            FatouratiClient.GetPaymentDetailsAsync(Arg.Any<GetImpayesRequest>()).Returns((GetImpayesResponse?)null!);

            var ex = await Should.ThrowAsync<UserFriendlyException>(
                () => WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync()));

            // Note: this site uses the code-LESS UserFriendlyException overload, unlike the equivalent
            // site in GetPaymentDetailsAsync which passes PAYMENT_NO_FATOURATI_RESPONSE. Recorded as-is.
            ex.Code.ShouldBeNull();
            ex.Message.ShouldBe(Localized("Exception:Payment:NoFatouratiResponse"));
        }

        [Fact]
        public async Task Characterization_RetrieveLastBill_CardMethodAndFatouratiRejects_ThrowsFatouratiErrorWithBothDataKeys()
        {
            GivenAResolvableTerminalAnd(LastToken(paymentMethod: "PAYMENT_CARD"));
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));
            FatouratiClient.GetPaymentDetailsAsync(Arg.Any<GetImpayesRequest>())
                .Returns(new GetImpayesResponse { CodeRetour = "908", Msg = "ERREUR SYSTEME" });

            var ex = await Should.ThrowAsync<BusinessException>(
                () => WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync()));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_FATOURATI_ERROR);
            ex.Message.ShouldBe(string.Format(Localized("Exception:Payment:FatouratiError"), "908", "ERREUR SYSTEME"));
            ex.Data["CodeRetourFatourati"].ShouldBe("908");
            ex.Data["MsgFatourati"].ShouldBe("ERREUR SYSTEME");
        }

        [Fact]
        public async Task Characterization_RetrieveLastBill_CardMethodAndFatouratiAccepts_StoresExternalRefArticlesAndWaitsForApp2App()
        {
            GivenAResolvableTerminalAnd(LastToken(paymentMethod: "PAYMENT_CARD"));
            GivenEnabledPushMethods(NewPaymentMethod(PaymentMethodCodes.CARD));
            FatouratiClient.GetPaymentDetailsAsync(Arg.Any<GetImpayesRequest>())
                .Returns(new GetImpayesResponse
                {
                    CodeRetour = PaymentConsts.FatouratiSuccessCode,
                    RefTxFatourati = "FAT-REF-XYZ",
                    ImpayesParams = new List<ImpayeParam>
                    {
                        new() { IdArticle = "ART-1", PrixTTC = 1234.50m, TypeArticle = 0 }
                    }
                });

            var dto = await WithUnitOfWorkAsync(() => CreateSut().RetrieveLastBillFatouratiAsync());

            dto.PaymentMethod.ShouldBe(PaymentMethodCodes.CARD);
            dto.PaymentStatus.ShouldBe(PaymentStatus.PushedWaitingApp2App);
            dto.ExternalRef.ShouldBe("FAT-REF-XYZ");
            dto.Articles.Count.ShouldBe(1);
            dto.Articles[0].IdArticle.ShouldBe("ART-1");

            var entity = await ReadPaymentAsync(dto.Id);
            entity.ExternalRef.ShouldBe("FAT-REF-XYZ");
            entity.PaymentStatus.ShouldBe(PaymentStatus.PushedWaitingApp2App);
        }
    }
}
