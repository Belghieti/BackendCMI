// ---------------------------------------------------------------------------------------------
// ADR-002 on the catalogue side. MerchantConfiguration used to forward the TPE's INTERNAL payment-method
// code raw as the Fatourati modeID and select the MAC key with that same value; the Payment service
// mapped it. The two services therefore signed the same cash request with different key rows.
// Now both build the wire code through the shared PaymentMethodCodeMapper and select the key by the
// internal code. Nothing here reaches Fatourati: the request mapper and the MAC helper are exercised
// directly, with a recording secret resolver.
// ---------------------------------------------------------------------------------------------

using System;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.MerchantConfiguration.Consts;
using CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Helpers;
using CMIBills.MerchantConfiguration.Services.Authorization;
using CMIBills.MerchantConfiguration.Services.Dtos.Billers;
using CMIBills.MerchantConfiguration.Services.Dtos.Bills;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;
using CMIBills.Shared.Fatourati;
using CMIBills.Shared.Payments;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Xunit;
// Aliases rather than `using static`: an `Internal` namespace exists in this service's namespace tree and
// would shadow the nested vocabulary class.
using InternalCodes = CMIBills.Shared.Payments.PaymentMethodVocabulary.Internal;
using Wire = CMIBills.Shared.Payments.PaymentMethodVocabulary.FatouratiWire;

namespace CMIBills.MerchantConfiguration.MenuTests.Fatourati
{
    public class FatouratiModeIdBoundaryTests
    {
        private const string Operator = "OP-1";
        private const string Secret = "45DDA5795C9FA01C28DA0E0CBF2AF908";

        // ----------------------------------------------------------------------------- request mapper

        [Theory]
        [InlineData(InternalCodes.Card, Wire.Card)]     // "1" -> "1"
        [InlineData(InternalCodes.Cash, Wire.Cash)]     // "3" -> "2": the pair this service used to get wrong
        [InlineData(InternalCodes.Cheque, Wire.Cheque)] // "4" -> "4"
        public void TheThreeCatalogueRequests_CarryTheWireCode_AndKeepTheInternalCodeForTheKey(string internalCode, string wire)
        {
            var requests = new FatouratiBaseRequest[]
            {
                FatouratiRequestMapper.ToGetBillersRequest(NewBillersRequest(internalCode), Operator),
                FatouratiRequestMapper.ToGetBillsRequest(NewBillsRequest(internalCode), Operator),
                FatouratiRequestMapper.ToGetFormsRequest(NewFormsRequest(internalCode), Operator),
            };

            foreach (var request in requests)
            {
                request.ModeID.ShouldBe(wire);                          // on the envelope and in the hash
                request.InternalPaymentMethod.ShouldBe(internalCode);  // selects the key
                request.TypeCanal.ShouldBe(FatouratiConsts.DefaultPaymentChannel);
                request.AquereurID.ShouldBe(Operator);
            }
        }

        [Theory]
        [InlineData(InternalCodes.Fatourati)] // QR never goes to the Fatourati SOAP API
        [InlineData("EXTRACTIVE")]       // a menu-line payment MODE is not a payment METHOD
        [InlineData("")]
        public void UnsupportedCodes_AreRefusedBeforeTheRequestExists(string code)
        {
            Should.Throw<UnsupportedPaymentMethodException>(() => FatouratiRequestMapper.ToGetBillersRequest(NewBillersRequest(code), Operator))
                .Code.ShouldBe(UnsupportedPaymentMethodException.ErrorCode);
            Should.Throw<UnsupportedPaymentMethodException>(() => FatouratiRequestMapper.ToGetBillsRequest(NewBillsRequest(code), Operator))
                .Code.ShouldBe(UnsupportedPaymentMethodException.ErrorCode);
            Should.Throw<UnsupportedPaymentMethodException>(() => FatouratiRequestMapper.ToGetFormsRequest(NewFormsRequest(code), Operator))
                .Code.ShouldBe(UnsupportedPaymentMethodException.ErrorCode);
        }

        [Fact]
        public void BillersWithoutAPaymentMode_IsRefusedWithTheCode_NotWithAKeyLookupForNull()
        {
            // PaymentMode is optional on the billers contract. Before, a missing value reached the resolver
            // as a (op, 9, null) triplet and surfaced as FATOURATI_SYSTEM_KEY_NOT_FOUND; now the request is
            // refused for what it is.
            var ex = Should.Throw<UnsupportedPaymentMethodException>(
                () => FatouratiRequestMapper.ToGetBillersRequest(NewBillersRequest(null), Operator));

            ex.PaymentMethod.ShouldBeNull();
            ex.Data["PaymentMethod"].ShouldBe(string.Empty);
        }

        // ----------------------------------------------------------------------------- MAC helper

        [Fact]
        public async Task TheMacHelper_SelectsTheKeyByTheInternalCode_OnAllThreeRequests()
        {
            var resolver = RecordingResolver();
            var helper = new FatouratiMacHelper(resolver, NullLogger<FatouratiMacHelper>.Instance);

            await helper.GenerateForGetBillersAsync(FatouratiRequestMapper.ToGetBillersRequest(NewBillersRequest(InternalCodes.Cash), Operator));
            await helper.GenerateForGetBillsAsync(FatouratiRequestMapper.ToGetBillsRequest(NewBillsRequest(InternalCodes.Cash), Operator));
            await helper.GenerateForGetFormsAsync(FatouratiRequestMapper.ToGetFormsRequest(NewFormsRequest(InternalCodes.Cash), Operator));

            await resolver.Received(3).ResolveAsync(Operator, FatouratiConsts.DefaultPaymentChannel, InternalCodes.Cash, Arg.Any<CancellationToken>());
            await resolver.DidNotReceive().ResolveAsync(Operator, FatouratiConsts.DefaultPaymentChannel, Wire.Cash, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task TheHashCoversTheWireCode_NotTheKeySelectionField()
        {
            // Same request, one field changed. Changing ModeID must change the MAC (Fatourati re-computes it
            // from the envelope). Changing InternalPaymentMethod must NOT: it is never on the wire.
            var helper = new FatouratiMacHelper(RecordingResolver(), NullLogger<FatouratiMacHelper>.Instance);

            var baseline = FatouratiRequestMapper.ToGetBillersRequest(NewBillersRequest(InternalCodes.Card), Operator);
            var macBaseline = await helper.GenerateForGetBillersAsync(baseline);

            var otherKeyField = FatouratiRequestMapper.ToGetBillersRequest(NewBillersRequest(InternalCodes.Card), Operator);
            otherKeyField.DateServeur = baseline.DateServeur;
            otherKeyField.InternalPaymentMethod = InternalCodes.Cheque;
            (await helper.GenerateForGetBillersAsync(otherKeyField)).ShouldBe(macBaseline);

            var otherWire = FatouratiRequestMapper.ToGetBillersRequest(NewBillersRequest(InternalCodes.Card), Operator);
            otherWire.DateServeur = baseline.DateServeur;
            otherWire.ModeID = Wire.Cash;
            (await helper.GenerateForGetBillersAsync(otherWire)).ShouldNotBe(macBaseline);
        }

        // ----------------------------------------------------------------------------- HTTP contract

        [Fact]
        public void TheUnsupportedMethodCode_AnswersHttp400_LikeThePaymentService()
        {
            var options = new AbpExceptionHttpStatusCodeOptions();
            MerchantConfigurationHttpStatusCodes.Apply(options);

            options.ErrorCodeToHttpStatusCodeMappings[UnsupportedPaymentMethodException.ErrorCode]
                .ShouldBe(System.Net.HttpStatusCode.BadRequest);
        }

        [Fact]
        public void TheContractsPattern_IsTheSharedVocabularysPattern()
        {
            // MerchantConfiguration.Contracts cannot reference the shared package, so it repeats the literal.
            FatouratiConsts.PaymentMethodCodePattern.ShouldBe(InternalCodes.Pattern);
        }

        [Theory]
        [InlineData(typeof(GetBillersWithPaginationRequest))]
        [InlineData(typeof(GetBillsWithPaginationRequest))]
        [InlineData(typeof(FormsRequest))]
        public void TheTpeRequestDtos_ValidatePaymentModeAgainstTheInternalPattern(Type dto)
        {
            var attribute = dto.GetProperty("PaymentMode")!.GetCustomAttribute<RegularExpressionAttribute>();

            attribute.ShouldNotBeNull($"{dto.Name}.PaymentMode has no [RegularExpression]");
            attribute!.Pattern.ShouldBe(InternalCodes.Pattern);

            foreach (var code in InternalCodes.All)
            {
                attribute.IsValid(code).ShouldBeTrue($"{dto.Name} must accept internal code {code}");
            }

            attribute.IsValid("5").ShouldBeFalse();
            attribute.IsValid("EXTRACTIVE").ShouldBeFalse();
        }

        // ----------------------------------------------------------------------------- fixtures

        private static IFatouratiSecretKeyResolver RecordingResolver()
        {
            var resolver = Substitute.For<IFatouratiSecretKeyResolver>();
            resolver
                .ResolveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(Secret);
            return resolver;
        }

        private static GetBillersWithPaginationRequest NewBillersRequest(string? paymentMode) => new()
        {
            PaymentMode = paymentMode,
            OperatorCode = Operator,
            TerminalCode = "T-1",
            PdvCode = "PDV-1"
        };

        private static GetBillsWithPaginationRequest NewBillsRequest(string paymentMode) => new()
        {
            PaymentMode = paymentMode,
            OperatorCode = Operator,
            TerminalCode = "T-1",
            BillerCode = "0001",
            PdvCode = "PDV-1"
        };

        private static FormsRequest NewFormsRequest(string paymentMode) => new()
        {
            PaymentMode = paymentMode,
            OperatorCode = Operator,
            TerminalCode = "T-1",
            BillerCode = "0001",
            BillCode = "01",
            PdvCode = "PDV-1"
        };
    }
}
