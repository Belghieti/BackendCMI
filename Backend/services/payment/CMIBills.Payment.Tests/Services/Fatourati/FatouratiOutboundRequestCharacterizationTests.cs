// ---------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — S0.1 "the AquereurID oracle" (SEAM-2: the full outbound SOAP capture).
//
// End-to-end at the outbound-adapter level: real FatouratiMacHelper + real FatouratiEnvelopeBuilder
// behind FatouratiGetImpayesService / FatouratiSetConfirmationService / FatouratiSetAnnulationService,
// with only the HTTP hop faked. What the fake connection receives IS the literal outbound request,
// so these tests assert on the wire bytes: the merchant identity and the signature that authenticates
// it, together, in one string.
//
// They also pin the two ordering facts that matter operationally:
//   * the MAC is computed FIRST, before the mock check and before the envelope — an unknown
//     (AquereurID, TypeCanal, ModeID) triplet fails closed with no HTTP call at all;
//   * mock mode short-circuits AFTER the MAC, so the secret triplet is still resolved.
//
// These tests describe CURRENT behaviour and are expected to be GREEN.
// A failure means either a real regression or a deliberate change that must be reviewed.
// ---------------------------------------------------------------------------------------------

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.HttpCommunications.Fatourati;
using CMIBills.Payment.HttpCommunications.Fatourati.Annulation;
using CMIBills.Payment.HttpCommunications.Fatourati.Confirmation;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.HttpCommunications.Fatourati.Impayes;
using CMIBills.Payment.Localization;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.FatouratiApiClients;
using CMIBills.Shared.Fatourati;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class FatouratiOutboundRequestCharacterizationTests
    {
        #region SEAM-2 — the captured SOAP carries AquereurID and the MAC that AquereurID selected

        [Fact]
        public async Task Characterization_GetImpayes_OutboundSoap_CarriesTheAquereurIdAndItsMac()
        {
            var connection = NewCapturingConnection(out var captured);
            var service = NewGetImpayesService(connection, NewSeededResolver());

            var request = FatouratiCharacterizationData.NewGetImpayesRequest("789");

            await service.ExecuteAsync(request);

            captured.Value.ShouldNotBeNull();
            captured.Value!.ShouldContain("<aquereurID xsi:type=\"soapenc:string\">789</aquereurID>");
            captured.Value!.ShouldContain(
                "<MAC xsi:type=\"xsd:base64Binary\">" +
                FatouratiCharacterizationData.GoldenGetImpayesMac789 + "</MAC>");

            // The service also stamps the MAC back onto the request object it was given.
            request.MAC.ShouldBe(FatouratiCharacterizationData.GoldenGetImpayesMac789);
        }

        [Fact]
        public async Task Characterization_GetImpayes_OutboundSoap_ChangingOnlyTheOperatorChangesTheSignature()
        {
            // The single-field change that redirects which merchant's key authenticates the call.
            var connection789 = NewCapturingConnection(out var captured789);
            await NewGetImpayesService(connection789, NewSeededResolver())
                .ExecuteAsync(FatouratiCharacterizationData.NewGetImpayesRequest("789"));

            var connection987 = NewCapturingConnection(out var captured987);
            await NewGetImpayesService(connection987, NewSeededResolver())
                .ExecuteAsync(FatouratiCharacterizationData.NewGetImpayesRequest("987"));

            captured789.Value!.ShouldContain("<aquereurID xsi:type=\"soapenc:string\">789</aquereurID>");
            captured789.Value!.ShouldContain(FatouratiCharacterizationData.GoldenGetImpayesMac789);

            captured987.Value!.ShouldContain("<aquereurID xsi:type=\"soapenc:string\">987</aquereurID>");
            captured987.Value!.ShouldContain(FatouratiCharacterizationData.GoldenGetImpayesMac987);

            captured987.Value.ShouldNotBe(captured789.Value);
        }

        [Fact]
        public async Task Characterization_SetConfirmation_OutboundSoap_CarriesTheAquereurIdAndItsMac()
        {
            var connection = NewCapturingConnection(out var captured);
            var service = NewSetConfirmationService(connection, NewSeededResolver());

            var request = FatouratiCharacterizationData.NewSetConfirmationRequest("987");

            await service.ExecuteAsync(request);

            captured.Value!.ShouldContain("<aquereurID xsi:type=\"soapenc:string\">987</aquereurID>");
            captured.Value!.ShouldContain(
                "<MAC xsi:type=\"xsd:base64Binary\">" +
                FatouratiCharacterizationData.GoldenSetConfirmationMac987 + "</MAC>");
            request.MAC.ShouldBe(FatouratiCharacterizationData.GoldenSetConfirmationMac987);
        }

        [Fact]
        public async Task Characterization_SetAnnulation_OutboundSoap_CarriesTheAquereurIdAndItsMac()
        {
            var connection = NewCapturingConnection(out var captured);
            var service = NewSetAnnulationService(connection, NewSeededResolver());

            var request = FatouratiCharacterizationData.NewSetAnnulationRequest("987");

            await service.ExecuteAsync(request);

            captured.Value!.ShouldContain("<impl:setAnnulation ");
            captured.Value!.ShouldContain("<aquereurID xsi:type=\"soapenc:string\">987</aquereurID>");
            captured.Value!.ShouldContain(
                "<MAC xsi:type=\"xsd:base64Binary\">" +
                FatouratiCharacterizationData.GoldenSetConfirmationMac987 + "</MAC>");
        }

        #endregion

        #region MAC-5 — an unknown triplet fails closed BEFORE any HTTP call

        [Fact]
        public async Task Characterization_GetImpayes_UnknownTriplet_NeverReachesTheConnectionOrTheEnvelope()
        {
            var resolver = Substitute.For<IFatouratiSecretKeyResolver>();
            resolver
                .ResolveAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Throws(new FatouratiKeyNotFoundException("999", "9", "1"));

            var connection = NewCapturingConnection(out var captured);
            var envelopes = Substitute.For<IFatouratiEnvelopeBuilder>();
            var service = NewGetImpayesService(connection, resolver, envelopes);

            var ex = await Should.ThrowAsync<BusinessException>(
                () => service.ExecuteAsync(FatouratiCharacterizationData.NewGetImpayesRequest("999")));

            ex.Code.ShouldBe("FATOURATI_SYSTEM_KEY_NOT_FOUND");
            ex.Data["AquereurID"].ShouldBe("999");
            ex.Data["TypeCanal"].ShouldBe("9");
            ex.Data["ModeID"].ShouldBe("1");

            captured.Value.ShouldBeNull();
            await connection.DidNotReceiveWithAnyArgs().PostSoapAsync(default!, default);
            envelopes.DidNotReceiveWithAnyArgs().BuildGetImpayes(default!);
        }

        #endregion

        #region MOCK-MODE — short-circuits AFTER the MAC

        [Fact]
        public async Task Characterization_GetImpayes_MockMode_StillResolvesTheTripletAndSignsTheRequest()
        {
            var resolver = NewSeededResolver();
            var connection = NewCapturingConnection(out var captured);
            var envelopes = Substitute.For<IFatouratiEnvelopeBuilder>();

            var service = NewGetImpayesService(connection, resolver, envelopes, isMockEnabled: true);

            // RefTxFatourati is part of the MAC input, so it stays at its golden value here; the mock
            // echoes it back on the response.
            var request = FatouratiCharacterizationData.NewGetImpayesRequest("789");
            request.RefTxFatourati.ShouldBe("");

            var response = await service.ExecuteAsync(request);

            // The MAC was computed: the secret triplet WAS resolved even though nothing goes out.
            await resolver.Received(1).ResolveAsync("789", "9", "1", Arg.Any<CancellationToken>());
            request.MAC.ShouldBe(FatouratiCharacterizationData.GoldenGetImpayesMac789);

            // ...but neither the envelope nor the connection is touched.
            envelopes.DidNotReceiveWithAnyArgs().BuildGetImpayes(default!);
            await connection.DidNotReceiveWithAnyArgs().PostSoapAsync(default!, default);
            captured.Value.ShouldBeNull();

            // The canned mock payload is returned verbatim.
            response.CodeRetour.ShouldBe("000");
            response.Msg.ShouldBe("Impayés récupérés avec succès");
            response.CodeDevise.ShouldBe("504");
            response.MontantTotalTTC.ShouldBe(200m);
            response.NbreCreances.ShouldBe(1);
            response.RefTxFatourati.ShouldBe(request.RefTxFatourati);
        }

        [Fact]
        public async Task Characterization_SetConfirmation_MockMode_StillResolvesTheTripletAndSignsTheRequest()
        {
            var resolver = NewSeededResolver();
            var connection = NewCapturingConnection(out var captured);
            var envelopes = Substitute.For<IFatouratiEnvelopeBuilder>();

            var service = NewSetConfirmationService(connection, resolver, envelopes, isMockEnabled: true);

            var request = FatouratiCharacterizationData.NewSetConfirmationRequest("987");

            await service.ExecuteAsync(request);

            await resolver.Received(1).ResolveAsync("987", "9", "1", Arg.Any<CancellationToken>());
            request.MAC.ShouldBe(FatouratiCharacterizationData.GoldenSetConfirmationMac987);

            envelopes.DidNotReceiveWithAnyArgs().BuildSetConfirmation(default!);
            await connection.DidNotReceiveWithAnyArgs().PostSoapAsync(default!, default);
            captured.Value.ShouldBeNull();
        }

        [Fact]
        public async Task Characterization_SetAnnulation_MockMode_StillResolvesTheTripletAndSignsTheRequest()
        {
            var resolver = NewSeededResolver();
            var connection = NewCapturingConnection(out _);
            var envelopes = Substitute.For<IFatouratiEnvelopeBuilder>();

            var service = NewSetAnnulationService(connection, resolver, envelopes, isMockEnabled: true);

            var request = FatouratiCharacterizationData.NewSetAnnulationRequest("987");

            await service.ExecuteAsync(request);

            await resolver.Received(1).ResolveAsync("987", "9", "1", Arg.Any<CancellationToken>());
            request.MAC.ShouldBe(FatouratiCharacterizationData.GoldenSetConfirmationMac987);

            envelopes.DidNotReceiveWithAnyArgs().BuildSetAnnulation(default!);
            await connection.DidNotReceiveWithAnyArgs().PostSoapAsync(default!, default);
        }

        #endregion

        #region Wiring helpers

        private sealed class Box<T>
        {
            public T? Value { get; set; }
        }

        private static IFatouratiConnection NewCapturingConnection(out Box<string> captured)
        {
            var box = new Box<string>();
            captured = box;

            var connection = Substitute.For<IFatouratiConnection>();
            connection
                .PostSoapAsync(Arg.Any<string>(), Arg.Any<int?>())
                .Returns(callInfo =>
                {
                    box.Value = callInfo.ArgAt<string>(0);
                    return "<response/>";
                });

            return connection;
        }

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

        private static IConfiguration NewConfiguration(bool isMockEnabled)
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["RemoteServices:FatouratiService:IsMockEnabled"] = isMockEnabled ? "true" : "false",
                    ["RemoteServices:FatouratiService:BaseUrl"] = "http://fatourati.invalid/soap"
                })
                .Build();
        }

        private static IStringLocalizer<PaymentResource> NewLocalizer()
        {
            var localizer = Substitute.For<IStringLocalizer<PaymentResource>>();

            localizer[Arg.Any<string>()]
                .Returns(callInfo => new LocalizedString(callInfo.ArgAt<string>(0), callInfo.ArgAt<string>(0)));

            localizer[Arg.Any<string>(), Arg.Any<object[]>()]
                .Returns(callInfo => new LocalizedString(callInfo.ArgAt<string>(0), callInfo.ArgAt<string>(0)));

            return localizer;
        }

        private static FatouratiGetImpayesService NewGetImpayesService(
            IFatouratiConnection connection,
            IFatouratiSecretKeyResolver resolver,
            IFatouratiEnvelopeBuilder? envelopes = null,
            bool isMockEnabled = false)
        {
            var parser = Substitute.For<IFatouratiParser>();
            parser.ParseGetImpayes(Arg.Any<string>()).Returns(new GetImpayesResponse());

            return new FatouratiGetImpayesService(
                connection,
                envelopes ?? new FatouratiEnvelopeBuilder(),
                parser,
                new FatouratiMacHelper(resolver, NullLogger<FatouratiMacHelper>.Instance),
                NewConfiguration(isMockEnabled),
                NullLogger<FatouratiGetImpayesService>.Instance,
                NewLocalizer());
        }

        private static FatouratiSetConfirmationService NewSetConfirmationService(
            IFatouratiConnection connection,
            IFatouratiSecretKeyResolver resolver,
            IFatouratiEnvelopeBuilder? envelopes = null,
            bool isMockEnabled = false)
        {
            var parser = Substitute.For<IFatouratiParser>();
            parser.ParseSetConfirmation(Arg.Any<string>()).Returns(new SetConfirmationResponse());

            return new FatouratiSetConfirmationService(
                connection,
                envelopes ?? new FatouratiEnvelopeBuilder(),
                parser,
                new FatouratiMacHelper(resolver, NullLogger<FatouratiMacHelper>.Instance),
                NewConfiguration(isMockEnabled),
                NullLogger<FatouratiSetConfirmationService>.Instance,
                NewLocalizer());
        }

        private static FatouratiSetAnnulationService NewSetAnnulationService(
            IFatouratiConnection connection,
            IFatouratiSecretKeyResolver resolver,
            IFatouratiEnvelopeBuilder? envelopes = null,
            bool isMockEnabled = false)
        {
            var parser = Substitute.For<IFatouratiParser>();
            parser.ParseSetAnnulation(Arg.Any<string>()).Returns(new SetAnnulationResponse());

            return new FatouratiSetAnnulationService(
                connection,
                envelopes ?? new FatouratiEnvelopeBuilder(),
                parser,
                new FatouratiMacHelper(resolver, NullLogger<FatouratiMacHelper>.Instance),
                NewConfiguration(isMockEnabled),
                NullLogger<FatouratiSetAnnulationService>.Instance,
                NewLocalizer());
        }

        #endregion
    }
}
