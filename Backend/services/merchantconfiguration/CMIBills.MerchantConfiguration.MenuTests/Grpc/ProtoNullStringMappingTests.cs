// ---------------------------------------------------------------------------------------------------
// proto3 has no null string, and AutoMapper will happily try to assign one.
//
// 2026-09-15, SoftPOS 18000023, POST /api/payment/declarative/declare-payment:
//
//     503  {"code":"PAYMENT_DIRECTORY_UNAVAILABLE", "data":{"UpstreamGrpcStatus":"Internal"}}
//
// MerchantConfiguration was up. Its log:
//
//     AutoMapper.AutoMapperMappingException: Error mapping types.
//       OperatorInfoDto -> GetOperatorByCodeResponse
//       Destination Member: ParentCompanyId
//       ---> System.ArgumentNullException: Value cannot be null. (Parameter 'value')
//
// Operator 789 (DGSN 789) is the one live operator whose ParentCompanyId column is NULL, and it is the
// operator on that terminal's chain. The generated setter rejected the null, the exception escaped the
// map unhandled, the gRPC interceptor rendered it Internal, and Payment reported its directory as
// unavailable — a whole-service outage story for one empty nullable column.
//
// The fix is AddTransform<string>(s => s ?? "") on every DTO -> protobuf map. These tests are what keep
// it on: the first is the reported instance, the second is the sweep, expressed so that a new proto map
// added without the transform fails here rather than in production.
// ---------------------------------------------------------------------------------------------------

using System;
using System.Linq;
using AutoMapper;
using AutoMapper.Internal;
using CMIBills.MerchantConfiguration.ObjectMapping;
using CMIBills.MerchantConfiguration.Services.Dtos.Operators;
using Google.Protobuf;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    public class ProtoNullStringMappingTests
    {
        private static IMapper BuildMapper() =>
            BuildConfig().CreateMapper();

        private static MapperConfiguration BuildConfig() =>
            new MapperConfiguration(c => c.AddProfile<MerchantConfigurationApplicationAutoMapperProfile>());

        [Fact]
        public void AnOperatorWithNoParentCompany_MapsToAnEmptyString_NotAnException()
        {
            var operatorInfo = new OperatorInfoDto
            {
                ParentCompanyId = null,          // the column that took declare-payment down
                LicenseExpiryDate = DateTime.UtcNow
            };

            var response = BuildMapper().Map<OperatorInfoDto, GetOperatorByCodeResponse>(operatorInfo);

            response.ParentCompanyId.ShouldBe(string.Empty);
        }

        [Fact]
        public void EveryNullableStringOnThatResponse_SurvivesBeingNull()
        {
            // Not just the one member that was reported. An OperatorInfoDto straight out of `new` has
            // every string null, which is the worst case a NULL-heavy row can produce.
            var response = BuildMapper().Map<OperatorInfoDto, GetOperatorByCodeResponse>(
                new OperatorInfoDto { LicenseExpiryDate = DateTime.UtcNow });

            response.ShouldNotBeNull();
            typeof(GetOperatorByCodeResponse).GetProperties()
                .Where(p => p.PropertyType == typeof(string) && p.CanRead)
                .ToList()
                .ForEach(p => p.GetValue(response).ShouldNotBeNull($"{p.Name} came back null"));
        }

        [Fact]
        public void EveryMapIntoAProtobufMessage_CarriesTheNullStringTransform()
        {
            // The sweep, as a test. Adding a CreateMap<X, SomethingResponse>() without the transform is
            // adding the same landmine back, and this is where that shows up.
            var protoMaps = BuildConfig().Internal().GetAllTypeMaps()
                .Where(tm => typeof(IMessage).IsAssignableFrom(tm.DestinationType))
                .ToList();

            protoMaps.ShouldNotBeEmpty("the profile is supposed to map into protobuf messages");

            var unguarded = protoMaps
                .Where(tm => !tm.ValueTransformers.Any(t => t.ValueType == typeof(string)))
                .Select(tm => $"{tm.SourceType.Name} -> {tm.DestinationType.Name}")
                .ToList();

            unguarded.ShouldBeEmpty(
                "these maps write into a protobuf message without AddTransform<string>(s => s ?? string.Empty), " +
                "so one NULL column will take the gRPC call down with StatusCode.Internal: "
                + string.Join(", ", unguarded));
        }
    }
}
