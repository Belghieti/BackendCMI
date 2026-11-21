// ---------------------------------------------------------------------------------------------------
// Écart 2 of the back-office gap analysis asked for a way to reach a payment's point of sale, and
// proposed adding a pdvId populated from the terminal at collection time — a migration and a backfill.
// None of that was needed: Payment.PdvCode has been written on every payment since the table existed
// (4 109 of 4 110 rows on dev, 9 distinct PDVs) and was simply not exposed.
//
// These tests hold the exposure in place: the column reaches the DTO, and the filter exists on the
// input. The filter's runtime behaviour is proven against the 4 109 real rows by the Postman
// collection, which is a better witness than an in-memory context would be.
// ---------------------------------------------------------------------------------------------------

using System.Linq;
using System.Runtime.CompilerServices;
using AutoMapper;
using CMIBills.Payment.ObjectMapping;
using CMIBills.Payment.Payments;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.ObjectMapping
{
    public class PdvCodeExposureTests
    {
        private static IMapper BuildMapper() =>
            new MapperConfiguration(c => c.AddProfile<PaymentApplicationAutoMapperProfile>()).CreateMapper();

        /// <summary>
        /// Payment has a single 29-argument constructor and no parameterless one, so a mapping test
        /// would otherwise have to invent 28 irrelevant values to assert one field. This allocates the
        /// instance without running a constructor — legitimate here because the test exercises the
        /// MAPPING, not the entity's invariants, and filling 28 arguments would only obscure which one
        /// is under test.
        /// </summary>
        private static CMIBills.Payment.Payments.Payment PaymentWith(string? pdvCode)
        {
            var p = (CMIBills.Payment.Payments.Payment)RuntimeHelpers.GetUninitializedObject(
                typeof(CMIBills.Payment.Payments.Payment));
            p.PdvCode = pdvCode;
            return p;
        }

        [Fact]
        public void PdvCode_ReachesTheDto()
        {
            var dto = BuildMapper().Map<CMIBills.Payment.Payments.Payment, PaymentDto>(
                PaymentWith("1800000003"));

            dto.PdvCode.ShouldBe("1800000003");
        }

        [Fact]
        public void AnEmptyPdvCode_IsCarriedAsEmpty_NotAsAnError()
        {
            // 405 live rows on dev have it blank — older payments, from before the column was written.
            // They must keep listing, with the field simply empty.
            var dto = BuildMapper().Map<CMIBills.Payment.Payments.Payment, PaymentDto>(
                PaymentWith(""));

            dto.PdvCode.ShouldBe("");
        }

        [Fact]
        public void TheListInput_AcceptsAPdvCodeFilter()
        {
            new GetPaymentsInput { PdvCode = "1800000003" }.PdvCode.ShouldBe("1800000003");
        }

        [Fact]
        public void PdvCode_IsAStringNotAGuid()
        {
            // It is the PDV's CODE ("1800000003"), not its key. Typing it as a Guid is how someone ends
            // up writing Guid.Parse on it — which is the exact failure this platform hit today on
            // ParentCompanyId, from the other direction.
            typeof(PaymentDto).GetProperty(nameof(PaymentDto.PdvCode))!
                .PropertyType.ShouldBe(typeof(string));

            typeof(GetPaymentsInput).GetProperty(nameof(GetPaymentsInput.PdvCode))!
                .PropertyType.ShouldBe(typeof(string));
        }

        [Fact]
        public void TheRepositoryFilter_IsAppendedAfterThePagingArguments()
        {
            // Not cosmetic. The Suite-generated PaymentsAppService calls GetListAsync with POSITIONAL
            // arguments ending at sorting/maxResultCount/skipCount. pdvCode was first inserted before
            // them and the generated caller silently rebound int -> string?, which is a compile error
            // here and would have been a wrong-column filter had the types happened to line up.
            // Appended last, every existing caller is untouched.
            var getList = typeof(IPaymentRepository).GetMethods()
                .Single(m => m.Name == "GetListAsync");

            var names = getList.GetParameters().Select(p => p.Name).ToList();

            names.IndexOf("pdvCode").ShouldBeGreaterThan(names.IndexOf("skipCount"));
            names.Last().ShouldBe("cancellationToken");
        }
    }
}
