// ---------------------------------------------------------------------------------------------
// EPIC 7 / S7.1 — THE PUSH PAYLOAD CONTRACT.
//
// ADR-002 gives a multi-merchant box exactly ONE ntfy topic, the host's. The topic therefore stops
// implying the merchant: a message landing on the box's socket could be for any merchant standing on
// it. ADR-003 moves the discriminator into the payload — and stops at two fields.
//
// This file pins that decision at the wire level, because it is the kind of decision that erodes:
// the next person with a bug to fix will want to "just add the operator code". The tests below fail
// if anyone does. The reason it must not be added is not tidiness — MethodSelection and
// CancellationRequest come BACK from the device, and a merchant code in a device-supplied body reads
// as authoritative while being worth nothing. S7.4 re-derives it server-side instead.
//
// Nothing here touches the flows; it is a contract test over the four DTOs and the serializer options
// the production NotificationApiClient uses.
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Notifications;
using CMIBills.Payment.Services.Dtos.Payments;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Notifications
{
    public class TpePushPayloadContractTests
    {
        /// <summary>
        /// The exact options <c>NotificationApiClient</c> serializes every push with. Copied rather than
        /// referenced because they are private to the client; a drift between the two would show up as a
        /// property-name mismatch in the assertions below.
        /// </summary>
        private static readonly JsonSerializerOptions WireOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private static readonly Type[] AllFourPayloadTypes =
        {
            typeof(TpePaymentPushPayload),
            typeof(TpeMethodSelectPayload),
            typeof(TpePaymentStatusPushPayload),
            typeof(TpeCancellationPushPayload)
        };

        /// <summary>Anything that would name the merchant outright rather than let the server derive it.</summary>
        private static readonly string[] ForbiddenOnTheWire =
        {
            "merchant", "operatorcode", "acquirer", "aquereur", "actorcode"
        };

        // =========================================================================================
        // The base itself
        // =========================================================================================

        [Fact]
        public void S71_TheSharedBase_IsAbstract_AndCarriesExactlyTerminalCodeAndPdvCode()
        {
            typeof(TpePushPayloadBase).IsAbstract.ShouldBeTrue(
                "the base describes a message shape, it is never sent on its own");

            var declared = typeof(TpePushPayloadBase)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Select(p => p.Name)
                .OrderBy(n => n, StringComparer.Ordinal)
                .ToArray();

            // ADR-003 stops at two. A third field here means the decision was reopened without the ADR.
            declared.ShouldBe(new[] { "PdvCode", "TerminalCode" });
        }

        [Theory]
        [MemberData(nameof(PayloadTypes))]
        public void S71_EveryPushPayloadType_InheritsTheSharedBase(Type payloadType)
        {
            payloadType.IsSubclassOf(typeof(TpePushPayloadBase)).ShouldBeTrue(
                payloadType.Name + " must carry the (TerminalCode, PdvCode) tuple: on a multi-merchant " +
                "box the topic no longer says which merchant a message is for");
        }

        public static IEnumerable<object[]> PayloadTypes() => AllFourPayloadTypes.Select(t => new object[] { t });

        // =========================================================================================
        // What reaches the wire
        // =========================================================================================

        [Fact]
        public void S71_TheTupleIsOnTheWire_UnderTheCamelCaseNamesTheDeviceReads()
        {
            foreach (var payload in EveryPayloadFilledIn())
            {
                var names = EnvelopePropertyNames(payload);

                names.ShouldContain("terminalCode", $"{payload.GetType().Name} must name the merchant's terminal");
                names.ShouldContain("pdvCode", $"{payload.GetType().Name} must name the merchant's PDV");

                var written = JsonSerializer.SerializeToNode(payload, payload.GetType(), WireOptions)!.AsObject();
                written["terminalCode"]!.GetValue<string>().ShouldBe(payload.TerminalCode);
                written["pdvCode"]!.GetValue<string>().ShouldBe(payload.PdvCode);
            }
        }

        [Fact]
        public void S71_NoMerchantOrOperatorCodeIsOnTheWire()
        {
            foreach (var payload in EveryPayloadFilledIn())
            {
                foreach (var name in EnvelopePropertyNames(payload))
                {
                    var lowered = name.ToLowerInvariant();

                    ForbiddenOnTheWire.Any(f => lowered.Contains(f)).ShouldBeFalse(
                        $"{payload.GetType().Name}.{name} names the merchant outright. ADR-003: the merchant " +
                        "is derivable from (terminalCode, pdvCode) and is already in the device's config; " +
                        "on the two return paths an explicit merchant code would look authoritative and be " +
                        "untrustworthy. Derive it server-side instead.");
                }
            }
        }

        [Fact]
        public void S71_TheEnvelopeOfEachTypeIsExactlyItsOldShapePlusTheTuple()
        {
            // Recorded so that ANY change to what the four envelopes say about identity — added, removed
            // or renamed — has to come through this test and be argued for.
            EnvelopePropertyNames(Filled(new TpePaymentPushPayload { PaymentReference = "R", PaymentMethode = "1", Payload = new GetImpayesResponse() }))
                .ShouldBe(new[] { "payloadType", "paymentReference", "paymentMethode", "payload", "terminalCode", "pdvCode" }, ignoreOrder: true);

            EnvelopePropertyNames(Filled(new TpeMethodSelectPayload { Payload = new MethodSelectDto() }))
                .ShouldBe(new[] { "payloadType", "payload", "terminalCode", "pdvCode" }, ignoreOrder: true);

            EnvelopePropertyNames(Filled(new TpePaymentStatusPushPayload { PaymentReference = "R", PaymentStatus = "Completed", Payload = new NotifyPaymentStatusDto() }))
                .ShouldBe(new[] { "payloadType", "paymentReference", "paymentStatus", "payload", "terminalCode", "pdvCode" }, ignoreOrder: true);

            EnvelopePropertyNames(Filled(new TpeCancellationPushPayload { PaymentReference = "R", PaymentStatus = "Void", CancellationType = "Void", Message = "m" }))
                .ShouldBe(new[] { "payloadType", "paymentReference", "paymentStatus", "cancellationType", "message", "terminalCode", "pdvCode" }, ignoreOrder: true);
        }

        [Fact]
        public void S71_PayloadTypeStillDiscriminatesTheFourMessages()
        {
            // The device switches on this before it ever looks at the tuple. Adding a base class must not
            // have disturbed it.
            JsonSerializer.SerializeToNode(Filled(new TpePaymentPushPayload()), WireOptions)!["payloadType"]!
                .GetValue<string>().ShouldBe("PaymentPush");
            JsonSerializer.SerializeToNode(Filled(new TpeMethodSelectPayload()), WireOptions)!["payloadType"]!
                .GetValue<string>().ShouldBe("MethodSelection");
            JsonSerializer.SerializeToNode(Filled(new TpePaymentStatusPushPayload()), WireOptions)!["payloadType"]!
                .GetValue<string>().ShouldBe("PaymentStatusUpdate");
            JsonSerializer.SerializeToNode(Filled(new TpeCancellationPushPayload()), WireOptions)!["payloadType"]!
                .GetValue<string>().ShouldBe("CancellationRequest");
        }

        // =========================================================================================
        // Additive: a device built before Epic 7 must still parse every message
        // =========================================================================================

        [Fact]
        public void S71_AnOldConsumerIgnoringTheTwoNewFields_StillParsesEveryValueItUsedToRead()
        {
            var cancellation = Filled(new TpeCancellationPushPayload
            {
                PaymentReference = "REF_9",
                PaymentStatus = "Void",
                CancellationType = "Void",
                Message = "Annulation demandée"
            });

            // Deserialized into the shape the fleet's current firmware knows: no TerminalCode, no PdvCode.
            var asOldClientSeesIt = JsonSerializer.Deserialize<PreEpic7Cancellation>(
                JsonSerializer.Serialize(cancellation, WireOptions),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            asOldClientSeesIt.ShouldNotBeNull();
            asOldClientSeesIt!.PayloadType.ShouldBe(cancellation.PayloadType);
            asOldClientSeesIt.PaymentReference.ShouldBe(cancellation.PaymentReference);
            asOldClientSeesIt.PaymentStatus.ShouldBe(cancellation.PaymentStatus);
            asOldClientSeesIt.CancellationType.ShouldBe(cancellation.CancellationType);
            asOldClientSeesIt.Message.ShouldBe(cancellation.Message);
        }

        [Fact]
        public void S71_AStandaloneTerminalGetsTheTupleToo_DescribingItself()
        {
            // Nothing in the payload distinguishes a standalone terminal from a hosted one: for a
            // standalone row the box and the merchant are the same row, so the tuple simply describes the
            // terminal the message was always going to. One shape, one parser on the device.
            var payload = new TpePaymentPushPayload { TerminalCode = "12345", PdvCode = "PDV001" };

            var written = JsonSerializer.SerializeToNode(payload, WireOptions)!.AsObject();

            written["terminalCode"]!.GetValue<string>().ShouldBe("12345");
            written["pdvCode"]!.GetValue<string>().ShouldBe("PDV001");
        }

        /// <summary>The pre-Epic-7 shape of the cancellation envelope, verbatim.</summary>
        private sealed class PreEpic7Cancellation
        {
            public string PayloadType { get; set; }
            public string PaymentReference { get; set; }
            public string PaymentStatus { get; set; }
            public string CancellationType { get; set; }
            public string Message { get; set; }
        }

        // =========================================================================================
        // helpers
        // =========================================================================================

        private static TPayload Filled<TPayload>(TPayload payload) where TPayload : TpePushPayloadBase
        {
            payload.TerminalCode = "HOSTED-A1";
            payload.PdvCode = "PDV001";
            return payload;
        }

        private static IEnumerable<TpePushPayloadBase> EveryPayloadFilledIn()
        {
            yield return Filled(new TpePaymentPushPayload { PaymentReference = "R", PaymentMethode = "1", Payload = new GetImpayesResponse() });
            yield return Filled(new TpeMethodSelectPayload { Payload = new MethodSelectDto() });
            yield return Filled(new TpePaymentStatusPushPayload { PaymentReference = "R", PaymentStatus = "Completed", Payload = new NotifyPaymentStatusDto() });
            yield return Filled(new TpeCancellationPushPayload { PaymentReference = "R", PaymentStatus = "Void", CancellationType = "Void", Message = "m" });
        }

        /// <summary>
        /// The names at the TOP level of the message — the envelope Epic 7 owns. The nested
        /// <c>payload</c> object is the biller/aggregator body each message has always carried and is
        /// deliberately out of scope: this test is about what the ENVELOPE says about identity.
        /// </summary>
        private static string[] EnvelopePropertyNames(TpePushPayloadBase payload)
        {
            var node = JsonSerializer.SerializeToNode(payload, payload.GetType(), WireOptions)!.AsObject();
            return node.Select(p => p.Key).ToArray();
        }
    }
}
