// ---------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — S0.1 "the AquereurID oracle": the MAC layer.
//
// THIS IS THE MONEY FILE. AquereurID is not merely a payload field: together with TypeCanal and
// ModeID it is the lookup key for the merchant secret that SIGNS the outbound transaction. These
// tests pin (a) that the secret is selected by exactly that triplet, (b) the byte-exact
// concatenation order that gets hashed, and (c) that changing only AquereurID changes the MAC.
//
// The two secret keys are the two rows the production seeder actually creates
// (MerchantConfigurationDataSeeder.cs:191-192), so "operator 987 signs a PDV that belongs to 789"
// is a real, reachable configuration — not a hypothetical.
//
// These tests describe CURRENT behaviour and are expected to be GREEN.
// A failure means either a real regression or a deliberate change that must be reviewed.
//
// Production under test:
//   services/payment/CMIBills.Payment/HttpCommunications/Fatourati/Helpers/FatouratiMacHelper.cs
// ---------------------------------------------------------------------------------------------

using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Shared.Fatourati;
using CMIBills.Shared.Payments;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class FatouratiMacAquereurIdCharacterizationTests
    {
        private static FatouratiMacHelper NewMacHelper(IFatouratiSecretKeyResolver resolver)
        {
            return new FatouratiMacHelper(resolver, NullLogger<FatouratiMacHelper>.Instance);
        }

        /// <summary>Resolver seeded exactly like production: 789/9/1 and 987/9/1, nothing else.</summary>
        private static IFatouratiSecretKeyResolver NewSeededResolver()
        {
            var resolver = Substitute.For<IFatouratiSecretKeyResolver>();

            resolver
                .ResolveAsync("789", "9", "1", Arg.Any<CancellationToken>())
                .Returns(FatouratiCharacterizationData.SecretKey789);

            resolver
                .ResolveAsync("987", "9", "1", Arg.Any<CancellationToken>())
                .Returns(FatouratiCharacterizationData.SecretKey987);

            return resolver;
        }

        #region MAC-1 — the secret is selected by exactly (AquereurID, TypeCanal, ModeID)

        [Fact]
        public async Task Characterization_GenerateForGetImpayes_ResolvesTheSecretByTheTripletOnly()
        {
            var resolver = NewSeededResolver();
            var request = FatouratiCharacterizationData.NewGetImpayesRequest("789");

            await NewMacHelper(resolver).GenerateForGetImpayesAsync(request);

            await resolver.Received(1).ResolveAsync("789", "9", "1", Arg.Any<CancellationToken>());
            await resolver.ReceivedWithAnyArgs(1).ResolveAsync(default!, default!, default!, default);
        }

        [Fact]
        public async Task Characterization_GenerateForSetConfirmation_ResolvesTheSecretByTheTripletOnly()
        {
            var resolver = NewSeededResolver();
            var request = FatouratiCharacterizationData.NewSetConfirmationRequest("789");

            await NewMacHelper(resolver).GenerateForSetConfirmationAsync(request);

            await resolver.Received(1).ResolveAsync("789", "9", "1", Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Characterization_GenerateForSetAnnulation_ResolvesTheSecretByTheTripletOnly()
        {
            var resolver = NewSeededResolver();
            var request = FatouratiCharacterizationData.NewSetAnnulationRequest("789");

            await NewMacHelper(resolver).GenerateForSetAnnulationAsync(request);

            await resolver.Received(1).ResolveAsync("789", "9", "1", Arg.Any<CancellationToken>());
        }

        #endregion

        #region MAC-2 / MAC-3 — golden values (byte-exact concatenation order)

        [Fact]
        public async Task Characterization_GetImpayesMac_IsBase64Md5OfTheDocumentedConcatenation()
        {
            var resolver = NewSeededResolver();
            var request = FatouratiCharacterizationData.NewGetImpayesRequest("789");

            var mac = await NewMacHelper(resolver).GenerateForGetImpayesAsync(request);

            mac.ShouldBe(FatouratiCharacterizationData.GoldenGetImpayesMac789);

            // Independently derive the same value from the documented hash input, so a change in the
            // concatenation ORDER is distinguishable from a change in the hashing algorithm.
            mac.ShouldBe(Base64Md5(FatouratiCharacterizationData.GoldenGetImpayesHashInput789));
        }

        [Fact]
        public async Task Characterization_GetImpayesMac_IgnoresLocationOutletParamsAndMontant()
        {
            var resolver = NewSeededResolver();

            var request = FatouratiCharacterizationData.NewGetImpayesRequest("789");
            request.Location = "SOMEWHERE-ELSE";
            request.Outlet = "ANOTHER-OUTLET";
            request.Params = new List<Param> { new Param { NomChamp = "x", ValeurChamp = "y" } };

            var mac = await NewMacHelper(resolver).GenerateForGetImpayesAsync(request);

            mac.ShouldBe(FatouratiCharacterizationData.GoldenGetImpayesMac789);
        }

        [Fact]
        public async Task Characterization_SetConfirmationMac_IsBase64Md5OfTheDocumentedConcatenation()
        {
            var resolver = NewSeededResolver();
            var request = FatouratiCharacterizationData.NewSetConfirmationRequest("789");

            var mac = await NewMacHelper(resolver).GenerateForSetConfirmationAsync(request);

            mac.ShouldBe(FatouratiCharacterizationData.GoldenSetConfirmationMac789);
            mac.ShouldBe(Base64Md5(FatouratiCharacterizationData.GoldenSetConfirmationHashInput789));
        }

        [Fact]
        public async Task Characterization_SetAnnulationMac_IsByteIdenticalToTheSetConfirmationMac()
        {
            var resolver = NewSeededResolver();
            var request = FatouratiCharacterizationData.NewSetAnnulationRequest("789");

            var mac = await NewMacHelper(resolver).GenerateForSetAnnulationAsync(request);

            mac.ShouldBe(FatouratiCharacterizationData.GoldenSetConfirmationMac789);
        }

        [Fact]
        public async Task Characterization_SetAnnulationMac_ExcludesMerchantBadgeAndLast4Digits()
        {
            var resolver = NewSeededResolver();

            var request = FatouratiCharacterizationData.NewSetAnnulationRequest("789");
            request.MerchantBadge = "0";
            request.Last4Digits = "4242";

            var mac = await NewMacHelper(resolver).GenerateForSetAnnulationAsync(request);

            mac.ShouldBe(FatouratiCharacterizationData.GoldenSetConfirmationMac789);
        }

        [Fact]
        public async Task Characterization_SetConfirmationMac_ArticlesContributeOnlyTheirIdArticle_BetweenEmpreintAndModeId()
        {
            var resolver = NewSeededResolver();

            var request = FatouratiCharacterizationData.NewSetConfirmationRequest("789");
            request.ListeArticlesSelectionnes = new List<ArticleSelectionne>
            {
                new ArticleSelectionne { IdArticle = "ART-1", PrixTTC = 600m, TypeArticle = 0 },
                new ArticleSelectionne { IdArticle = "ART-2", PrixTTC = 400m, TypeArticle = 2 }
            };

            var mac = await NewMacHelper(resolver).GenerateForSetConfirmationAsync(request);

            const string expectedHashInput =
                "789PDV001247905504010001202601011200000000ART-1ART-211000.00P-AUTH-247905EXT-19" +
                FatouratiCharacterizationData.SecretKey789;

            mac.ShouldBe(Base64Md5(expectedHashInput));
            mac.ShouldBe("5wKd40YZxP3JlOvppb+pbg==");

            // PrixTTC / TypeArticle are NOT part of the signature.
            mac.ShouldNotBe(FatouratiCharacterizationData.GoldenSetConfirmationMac789);
        }

        #endregion

        #region MAC-4 — THE MONEY TEST: AquereurID alone decides which merchant signs

        [Fact]
        public async Task Characterization_SetConfirmation_ChangingOnlyAquereurId_ChangesTheSecretAndTheMac()
        {
            var resolver = NewSeededResolver();
            var macHelper = NewMacHelper(resolver);

            var requestForOperator789 = FatouratiCharacterizationData.NewSetConfirmationRequest("789");
            var requestForOperator987 = FatouratiCharacterizationData.NewSetConfirmationRequest("987");

            var mac789 = await macHelper.GenerateForSetConfirmationAsync(requestForOperator789);
            var mac987 = await macHelper.GenerateForSetConfirmationAsync(requestForOperator987);

            mac789.ShouldBe(FatouratiCharacterizationData.GoldenSetConfirmationMac789);
            mac987.ShouldBe(FatouratiCharacterizationData.GoldenSetConfirmationMac987);
            mac987.ShouldNotBe(mac789);

            await resolver.Received(1).ResolveAsync("789", "9", "1", Arg.Any<CancellationToken>());
            await resolver.Received(1).ResolveAsync("987", "9", "1", Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Characterization_GetImpayes_ChangingOnlyAquereurId_ChangesTheSecretAndTheMac()
        {
            var resolver = NewSeededResolver();
            var macHelper = NewMacHelper(resolver);

            var mac789 = await macHelper.GenerateForGetImpayesAsync(
                FatouratiCharacterizationData.NewGetImpayesRequest("789"));
            var mac987 = await macHelper.GenerateForGetImpayesAsync(
                FatouratiCharacterizationData.NewGetImpayesRequest("987"));

            mac789.ShouldBe(FatouratiCharacterizationData.GoldenGetImpayesMac789);
            mac987.ShouldBe(FatouratiCharacterizationData.GoldenGetImpayesMac987);
            mac987.ShouldNotBe(mac789);
        }

        #endregion

        #region MAC-5 — unknown triplet fails closed, before any hashing

        [Fact]
        public async Task Characterization_UnknownTriplet_PropagatesFatouratiKeyNotFound_WithTheTripletAttached()
        {
            var resolver = Substitute.For<IFatouratiSecretKeyResolver>();
            resolver
                .ResolveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Throws(new FatouratiKeyNotFoundException("999", "9", "1"));

            var request = FatouratiCharacterizationData.NewGetImpayesRequest("999");

            var ex = await Should.ThrowAsync<BusinessException>(
                () => NewMacHelper(resolver).GenerateForGetImpayesAsync(request));

            ex.Code.ShouldBe("FATOURATI_SYSTEM_KEY_NOT_FOUND");
            ex.Data["AquereurID"].ShouldBe("999");
            ex.Data["TypeCanal"].ShouldBe("9");
            ex.Data["ModeID"].ShouldBe("1");
            ex.ShouldBeOfType<FatouratiKeyNotFoundException>();

            // The request was never signed.
            request.MAC.ShouldBe(string.Empty);
        }

        #endregion

        #region MODEID / INTERNALPAYMENTMETHOD — the key is selected by the internal code, the hash covers the wire code (ADR-002)

        [Fact]
        public async Task CashPayment_SelectsTheKeyByTheInternalCode_OnEveryLeg_AndHashesTheWireCode()
        {
            // The defect this closes: one cash payment consulted Fatourati with key (op, 9, "3") — the details
            // flow overrode the mapped ModeID with the raw internal code — and confirmed itself with key
            // (op, 9, "2"), the mapped value. Now every request built from the payment resolves the SAME
            // triplet, keyed by the internal code, while the envelope and the hash carry Fatourati's "2".
            var resolver = Substitute.For<IFatouratiSecretKeyResolver>();
            resolver
                .ResolveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(FatouratiCharacterizationData.SecretKey789);

            var payment = FatouratiCharacterizationData.NewPayment(operatorCode: "789", paymentMethod: PaymentMethodCodes.CASH);
            var input = FatouratiCharacterizationData.NewStatusInput();
            var pdv = FatouratiCharacterizationData.NewPdv();

            var details = FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment);
            var confirmation = FatouratiRequestMapper.ToSetConfirmationRequest(payment, input, pdv);
            var annulation = FatouratiRequestMapper.ToSetAnnulationRequest(payment, input);

            foreach (var request in new FatouratiBaseRequest[] { details, confirmation, annulation })
            {
                request.ModeID.ShouldBe("2");                                    // wire
                request.InternalPaymentMethod.ShouldBe(PaymentMethodCodes.CASH); // key
            }

            var macHelper = NewMacHelper(resolver);
            await macHelper.GenerateForGetImpayesAsync(details);
            await macHelper.GenerateForSetConfirmationAsync(confirmation);
            await macHelper.GenerateForSetAnnulationAsync(annulation);

            await resolver.Received(3).ResolveAsync("789", "9", "3", Arg.Any<CancellationToken>());
            await resolver.DidNotReceive().ResolveAsync("789", "9", "2", Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task TheHashCoversTheWireCode_NotTheKeySelectionField()
        {
            // Same request, one field changed. Changing ModeID must change the MAC (Fatourati re-computes it
            // from the envelope). Changing InternalPaymentMethod must NOT: it selects the key and is never on
            // the wire — if it leaked into the hash, Fatourati could not verify a single cash request.
            var resolver = Substitute.For<IFatouratiSecretKeyResolver>();
            resolver
                .ResolveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(FatouratiCharacterizationData.SecretKey789);
            var macHelper = NewMacHelper(resolver);

            var baseline = FatouratiCharacterizationData.NewGetImpayesRequest("789");
            var macBaseline = await macHelper.GenerateForGetImpayesAsync(baseline);

            var otherKeyField = FatouratiCharacterizationData.NewGetImpayesRequest("789");
            otherKeyField.InternalPaymentMethod = PaymentMethodCodes.CHEQUE;
            (await macHelper.GenerateForGetImpayesAsync(otherKeyField)).ShouldBe(macBaseline);

            var otherWire = FatouratiCharacterizationData.NewGetImpayesRequest("789");
            otherWire.ModeID = "2";
            (await macHelper.GenerateForGetImpayesAsync(otherWire)).ShouldNotBe(macBaseline);
        }

        [Fact]
        public void QrPayment_IsRefusedBeforeAnyKeyLookup()
        {
            // Internal FATOURATI ("2") used to fall into the mapper's default arm => ModeID "" => a lookup for
            // (op, 9, "") that no key row answers. Now the request cannot even be built.
            var payment = FatouratiCharacterizationData.NewPayment(operatorCode: "789", paymentMethod: PaymentMethodCodes.FATOURATI);

            var ex = Should.Throw<UnsupportedPaymentMethodException>(
                () => FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment));

            ex.Code.ShouldBe(PaymentErrorCodes.PAYMENT_UNSUPPORTED_PAYMENT_METHOD);
            ex.Data["PaymentMethod"].ShouldBe(PaymentMethodCodes.FATOURATI);
        }

        [Fact]
        public async Task CardPayment_IsUnchanged_OneInBothVocabularies()
        {
            // Card is "1" internally and on the wire — the reason card-only campaigns never saw the drift.
            var resolver = Substitute.For<IFatouratiSecretKeyResolver>();
            resolver
                .ResolveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(FatouratiCharacterizationData.SecretKey789);

            var payment = FatouratiCharacterizationData.NewPayment(operatorCode: "789", paymentMethod: PaymentMethodCodes.CARD);

            var request = FatouratiRequestMapper.MapPaymentToFatouratiRequest(payment);
            request.ModeID.ShouldBe("1");
            request.InternalPaymentMethod.ShouldBe("1");

            await NewMacHelper(resolver).GenerateForGetImpayesAsync(request);

            await resolver.Received(1).ResolveAsync("789", "9", "1", Arg.Any<CancellationToken>());
        }

        #endregion

        #region NULL AquereurID reaches the resolver untranslated

        [Fact]
        public async Task Characterization_NullAquereurId_IsPassedToTheResolverAndContributesNothingToTheHash()
        {
            var resolver = Substitute.For<IFatouratiSecretKeyResolver>();
            resolver
                .ResolveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(FatouratiCharacterizationData.SecretKey789);

            var request = FatouratiCharacterizationData.NewSetConfirmationRequest("789");
            request.AquereurID = null!;

            var mac = await NewMacHelper(resolver).GenerateForSetConfirmationAsync(request);

            await resolver.Received(1).ResolveAsync(null!, "9", "1", Arg.Any<CancellationToken>());

            // StringBuilder.Append(null) appends nothing: the hash input is the "789" prefix removed.
            const string expectedHashInput =
                "PDV00124790550401000120260101120000000011000.00P-AUTH-247905EXT-19" +
                FatouratiCharacterizationData.SecretKey789;

            mac.ShouldBe(Base64Md5(expectedHashInput));
        }

        #endregion

        private static string Base64Md5(string input)
        {
            using var md5 = MD5.Create();
            return System.Convert.ToBase64String(md5.ComputeHash(Encoding.UTF8.GetBytes(input)));
        }
    }
}
