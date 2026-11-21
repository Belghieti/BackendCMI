using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CMIBills.MerchantConfiguration.ActorMenuLines;
using CMIBills.MerchantConfiguration.ActorRelations;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Authorization;
using CMIBills.MerchantConfiguration.UserActorAssignments;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests.Authorization
{
    /// <summary>
    /// Every actor-scoped WRITE is gated — asserted by reflection over the app services.
    ///
    /// <para>
    /// <b>What this proves, and what it does not.</b> These gates are mostly
    /// <c>[RequireActorAccess]</c>, an <c>IAsyncActionFilter</c>. A filter only runs inside the MVC
    /// pipeline, and this project deliberately has no ABP integration host — it instantiates classes
    /// directly with substitutes. So a unit test here <b>cannot execute the attribute</b> and cannot
    /// show that it denies an out-of-scope caller.
    /// </para>
    ///
    /// <para>
    /// What it can do, and what is actually at risk, is PLACEMENT. The sweep that produced this change
    /// found the reads gated and the writes not: nobody removed a gate, the gates were never added, and
    /// the asymmetry sat unnoticed because nothing asserted it. This test fails the build the moment any
    /// of these writes loses its gate or a new ungated write appears, which is the regression that
    /// actually happens. The attribute's own behaviour is exercised where it runs, in the pipeline.
    /// </para>
    ///
    /// <para>
    /// Writes that cannot be expressed by the attribute are listed in <see cref="CheckedInMethod"/>
    /// with the reason. That list is deliberately explicit: adding a name to it is a visible decision
    /// in a diff, which is the opposite of how these gaps arose.
    /// </para>
    ///
    /// <para>
    /// <b>Do not reintroduce <c>BindingFlags.DeclaredOnly</c> here.</b> The Suite splits every service
    /// into an abstract <c>…AppServiceBase</c> that declares the CRUD and a concrete <c>…AppService</c>
    /// that extends it. <c>DeclaredOnly</c> on the concrete type finds no write methods at all, so the
    /// first version of this test passed even with a gate deliberately deleted. It was caught only by
    /// removing one and checking the test went red — which it did not.
    /// </para>
    /// </summary>
    public class WriteGateCoverageTests
    {
        private static readonly string[] WriteMethods =
        {
            "CreateAsync", "UpdateAsync", "DeleteAsync", "DeleteByIdsAsync", "DeleteAllAsync"
        };

        /// <summary>
        /// Method → why the attribute cannot express it and what checks it instead. Every entry here is
        /// a real limitation of <c>RequireActorAccessAttribute</c>, not an exemption of convenience.
        /// </summary>
        private static readonly Dictionary<string, string> CheckedInMethod = new()
        {
            ["BillsAppService.CreateAsync"] =
                "BillCreateDto carries BillerId — the biller ENTITY's key, not its ActorId — so the hop "
                + "Biller.Id -> Biller.ActorId is done in-method via IActorAccessResolver.",
            ["ActorRelationsAppService.CreateAsync"] =
                "A relation has TWO actor ends; the attribute resolves one. Both must be in scope.",
            ["ActorRelationsAppService.UpdateAsync"] =
                "Two ends, and the row as it stands AND as it would become are both checked.",
            ["ActorRelationsAppService.DeleteAsync"] =
                "Two ends.",
            ["UserActorAssignmentsAppService.CreateAsync"] =
                "Checked in-method; kept after the ActorIdProperty port because the assignment's ActorId "
                + "is the anchor being GRANTED and the check reads better beside the cache invalidation.",
            ["UserActorAssignmentsAppService.DeleteByIdsAsync"] =
                "Takes a list; the attribute resolves one entity. Every row touched must be in scope.",
            ["UserActorAssignmentsAppService.DeleteAllAsync"] =
                "Takes a filter; same reason.",
        };

        public static IEnumerable<object[]> ScopedWriteServices() => new[]
        {
            new object[] { typeof(BillsAppService) },
            new object[] { typeof(BillersAppService) },
            new object[] { typeof(PointsOfServicesAppService) },
            new object[] { typeof(OperatorsAppService) },
            new object[] { typeof(ActorMenuLinesAppService) },
            new object[] { typeof(ActorRelationsAppService) },
            new object[] { typeof(UserActorAssignmentsAppService) },
        };

        [Theory]
        [MemberData(nameof(ScopedWriteServices))]
        public void EveryActorScopedWrite_IsEitherAttributedOrExplicitlyCheckedInMethod(Type serviceType)
        {
            var ungated = new List<string>();

            foreach (var method in serviceType
                         .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                         .Where(m => WriteMethods.Contains(m.Name)))
            {
                var key = $"{serviceType.Name}.{method.Name}";

                if (method.GetCustomAttributes(typeof(RequireActorAccessAttribute), inherit: true).Any())
                {
                    continue;
                }

                if (CheckedInMethod.ContainsKey(key))
                {
                    continue;
                }

                ungated.Add(key);
            }

            ungated.ShouldBeEmpty(
                "these writes carry neither [RequireActorAccess] nor an entry in CheckedInMethod, so an "
                + "entity the caller may not SEE could be written through the plain auto-API route — the "
                + "exact asymmetry the 2026-09-11 sweep found: "
                + string.Join(", ", ungated));
        }

        [Fact]
        public void TheInMethodExemptionList_DoesNotOutliveTheMethodsItExempts()
        {
            // An exemption for a method that no longer exists is worse than useless: it silently covers
            // whatever gets that name next. The list has to rot visibly.
            var services = ScopedWriteServices()
                .Select(o => (Type)o[0])
                .ToDictionary(t => t.Name, t => t);

            var stale = CheckedInMethod.Keys
                .Where(key =>
                {
                    var parts = key.Split('.');
                    return !services.TryGetValue(parts[0], out var type)
                           || !type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                                   .Any(m => m.Name == parts[1]);
                })
                .ToList();

            stale.ShouldBeEmpty(
                "these entries exempt a method that no longer exists on that service: "
                + string.Join(", ", stale));
        }

        [Fact]
        public void TheReadGates_AreStillThere_SoTheAsymmetryCannotReappearFromTheOtherSide()
        {
            // The sweep's shape was "read gated, write not". Half of it is now asserted above. This is
            // the other half: if someone removes a READ gate the asymmetry is gone, but so is the
            // protection, and that should fail just as loudly.
            var readGates = new[]
            {
                typeof(BillsAppService), typeof(BillersAppService),
                typeof(PointsOfServicesAppService), typeof(OperatorsAppService),
            };

            foreach (var type in readGates)
            {
                var get = type.GetMethod("GetAsync", BindingFlags.Public | BindingFlags.Instance);

                get.ShouldNotBeNull($"{type.Name}.GetAsync not found");
                get!.GetCustomAttributes(typeof(RequireActorAccessAttribute), inherit: true)
                    .ShouldNotBeEmpty($"{type.Name}.GetAsync lost its [RequireActorAccess]");
            }
        }
    }
}
