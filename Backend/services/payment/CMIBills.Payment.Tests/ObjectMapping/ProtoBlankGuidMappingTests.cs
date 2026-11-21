// ---------------------------------------------------------------------------------------------------
// The receiving half of the 2026-09-15 declare-payment outage.
//
// MerchantConfiguration used to CRASH mapping a NULL ParentCompanyId into a proto string (proto3 has no
// null string). With that fixed it now sends "" — which is how proto3 spells "absent" — and Payment
// crashed on the way back in:
//
//     AutoMapper.AutoMapperMappingException: Error mapping types.
//       GetOperatorByCodeResponse -> OperatorCompleteInfo
//       Destination Member: ParentCompanyId
//       ---> System.FormatException: Unrecognized Guid format.
//
// Guid.Parse("") throws. The profile already guarded most of its id parses with
// string.IsNullOrEmpty(...) ? Guid.Empty : ...; thirteen sites did not, and ParentCompanyId was one.
//
// These tests pin the rule for the whole profile rather than for the member that happened to be
// reported: any map reading an id off a protobuf message must survive that id being blank.
// ---------------------------------------------------------------------------------------------------

using System;
using System.Linq;
using AutoMapper;
using AutoMapper.Internal;
using CMIBills.MerchantConfiguration;
using CMIBills.Payment.ObjectMapping;
using CMIBills.Payment.Services.Dtos.Grpc.Operator;
using Google.Protobuf;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.ObjectMapping
{
    public class ProtoBlankGuidMappingTests
    {
        private static IMapper BuildMapper() =>
            new MapperConfiguration(c => c.AddProfile<PaymentApplicationAutoMapperProfile>()).CreateMapper();

        [Fact]
        public void AnOperatorWithNoParentCompany_MapsToGuidEmpty_NotAFormatException()
        {
            // Exactly what operator 789 (DGSN 789) puts on the wire.
            var response = new GetOperatorByCodeResponse
            {
                Id = Guid.NewGuid().ToString(),
                ActorId = Guid.NewGuid().ToString(),
                ActorTypeId = Guid.NewGuid().ToString(),
                OperatorTypeId = Guid.NewGuid().ToString(),
                ParentCompanyId = string.Empty          // absent, proto3-style
            };

            var info = BuildMapper().Map<GetOperatorByCodeResponse, OperatorCompleteInfo>(response);

            info.ParentCompanyId.ShouldBe(Guid.Empty);
        }

        [Fact]
        public void AProtoMessageWithEveryIdBlank_StillMaps()
        {
            // The worst case a NULL-heavy row produces once MerchantConfiguration stops throwing: every
            // string field default, i.e. "". A freshly constructed message IS that case.
            var info = BuildMapper().Map<GetOperatorByCodeResponse, OperatorCompleteInfo>(
                new GetOperatorByCodeResponse());

            info.ShouldNotBeNull();
            info.ParentCompanyId.ShouldBe(Guid.Empty);
            info.OperatorId.ShouldBe(Guid.Empty);
        }

        [Fact]
        public void NoMapFromAProtobufMessage_BlowsUpOnABlankId()
        {
            // The sweep, as a test, against the compiled maps rather than the source text. Every map
            // whose SOURCE is a protobuf message is handed a default instance — every string "" , which
            // is exactly what a NULL column now arrives as — and must not die parsing one.
            var config = new MapperConfiguration(c => c.AddProfile<PaymentApplicationAutoMapperProfile>());
            var mapper = config.CreateMapper();

            var protoSourced = config.Internal().GetAllTypeMaps()
                .Where(tm => typeof(IMessage).IsAssignableFrom(tm.SourceType))
                .ToList();

            protoSourced.ShouldNotBeEmpty("the profile is supposed to map FROM protobuf messages");

            var offenders = new System.Collections.Generic.List<string>();
            foreach (var tm in protoSourced)
            {
                try
                {
                    mapper.Map(Activator.CreateInstance(tm.SourceType), tm.SourceType, tm.DestinationType);
                }
                catch (Exception ex) when (RootCause(ex) is FormatException fe)
                {
                    offenders.Add($"{tm.SourceType.Name} -> {tm.DestinationType.Name}: {fe.Message}");
                }
                catch
                {
                    // Anything else is not this rule's business — a Timestamp conversion on a default
                    // message, say. This test is about blank ids only, deliberately.
                }
            }

            offenders.ShouldBeEmpty(
                "Guid.Parse(\"\") throws, and \"\" is how proto3 sends an absent id. Guard with "
                + "string.IsNullOrEmpty(...) ? Guid.Empty : Guid.Parse(...): "
                + string.Join(" | ", offenders));
        }

        private static Exception RootCause(Exception ex)
        {
            while (ex.InnerException != null)
            {
                ex = ex.InnerException;
            }

            return ex;
        }

    }
}
