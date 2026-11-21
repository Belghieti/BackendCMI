// ---------------------------------------------------------------------------------------------------
// THE CLASS GUARD for the "field on the entity but missing from its DTO" defect (2026-09-17 audit).
//
// A scalar on a domain entity that reaches the client but sits on none of the write DTOs is settable
// only by raw SQL; one that is in the DB and never returned is invisible. This has bitten the project
// repeatedly, one instance at a time (BillerType/LogoPath, then PrintMode, then the Biller lifecycle
// flags and the PDV token-TTL overrides). This test turns "we find these in production" into "the build
// fails the moment someone adds a column with no way to set or see it."
//
// It is data-driven: one row per aggregate. Adding an aggregate is one line. Each row carries an explicit
// allow-list for the scalars that are DELIBERATELY server-owned (write-hidden) or write-only (read-hidden)
// - so the test is green today and fails only on a NEW orphan scalar. The allow-list is the contract:
// adding a name to it is a reviewed decision that "this column is intentionally not on that DTO."
// ---------------------------------------------------------------------------------------------------

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests.Contracts
{
    public class DtoScalarCoverageTests
    {
        // ABP base/audit/framework scalars that are never DTO business fields.
        private static readonly HashSet<string> FrameworkProps = new(StringComparer.Ordinal)
        {
            "Id", "TenantId", "ConcurrencyStamp", "ExtraProperties",
            "CreationTime", "CreatorId", "LastModificationTime", "LastModifierId",
            "IsDeleted", "DeleterId", "DeletionTime",
        };

        public sealed class AggregateSpec
        {
            public required string Name { get; init; }
            public required Type Entity { get; init; }
            public required Type CreateDto { get; init; }
            public required Type UpdateDto { get; init; }
            public required Type ReadDto { get; init; }
            /// <summary>Scalars that deliberately have no WRITE path (server-owned / derived / redundant).</summary>
            public string[] WriteExempt { get; init; } = Array.Empty<string>();
            /// <summary>Scalars that deliberately have no READ path (write-only / secret).</summary>
            public string[] ReadExempt { get; init; } = Array.Empty<string>();
            public override string ToString() => Name;
        }

        public static IEnumerable<object[]> Aggregates() => new List<object[]>
        {
            new object[] { new AggregateSpec {
                Name = "Biller",
                Entity = typeof(Biller),
                CreateDto = typeof(BillerCreateDto),
                UpdateDto = typeof(BillerUpdateDto),
                ReadDto = typeof(BillerDto),
                // Foreign keys / actor linkage are set through the WithActor/actor pipeline, not the
                // Biller create/update DTOs; ParentActorId is derived from the operator relationship.
                WriteExempt = new[] { "ActorId", "ParentActorId" },
            }},
            new object[] { new AggregateSpec {
                Name = "PointsOfService",
                Entity = typeof(PointsOfService),
                // The back office authors a PDV through the WithActor pair (PDV + Actor together).
                CreateDto = typeof(PointsOfServiceWithActorCreateDto),
                UpdateDto = typeof(PointsOfServiceWithActorUpdateDto),
                ReadDto = typeof(PointsOfServiceDto),
                WriteExempt = new[] { "ActorId" }, // the actor id is the created actor's, not caller input
            }},
        };

        [Theory]
        [MemberData(nameof(Aggregates))]
        public void EveryEntityScalar_HasAWritePath_OrIsExplicitlyExempt(AggregateSpec spec)
        {
            var entityScalars = ScalarNames(spec.Entity);
            var writable = ScalarNames(spec.CreateDto).Union(ScalarNames(spec.UpdateDto)).ToHashSet(StringComparer.Ordinal);
            var exempt = spec.WriteExempt.ToHashSet(StringComparer.Ordinal);

            var gaps = entityScalars
                .Where(p => !writable.Contains(p) && !exempt.Contains(p))
                .OrderBy(p => p)
                .ToList();

            gaps.ShouldBeEmpty(
                $"{spec.Name}: these entity scalars reach the DB but have NO write DTO (settable only by " +
                $"SQL). Add them to the create/update DTO and wire them, or add the name to WriteExempt " +
                $"with a reason: {string.Join(", ", gaps)}");
        }

        [Theory]
        [MemberData(nameof(Aggregates))]
        public void EveryEntityScalar_HasAReadPath_OrIsExplicitlyExempt(AggregateSpec spec)
        {
            var entityScalars = ScalarNames(spec.Entity);
            var readable = ScalarNames(spec.ReadDto);
            var exempt = spec.ReadExempt.ToHashSet(StringComparer.Ordinal);

            var gaps = entityScalars
                .Where(p => !readable.Contains(p) && !exempt.Contains(p))
                .OrderBy(p => p)
                .ToList();

            gaps.ShouldBeEmpty(
                $"{spec.Name}: these entity scalars are in the DB but never returned by the read DTO. Add " +
                $"them to the read DTO, or add the name to ReadExempt with a reason: {string.Join(", ", gaps)}");
        }

        /// <summary>
        /// A "scalar" is a business value column: primitive, string, enum, Guid, DateTime(Offset),
        /// decimal, TimeSpan, or a nullable of those. Navigation properties, collections, and framework
        /// audit fields are not DTO business fields and are excluded.
        /// </summary>
        private static HashSet<string> ScalarNames(Type t)
        {
            return t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.GetIndexParameters().Length == 0)
                .Where(p => !FrameworkProps.Contains(p.Name))
                .Where(p => IsScalar(p.PropertyType))
                .Select(p => p.Name)
                .ToHashSet(StringComparer.Ordinal);
        }

        private static bool IsScalar(Type type)
        {
            var t = Nullable.GetUnderlyingType(type) ?? type;
            if (t.IsEnum) return true;
            if (t.IsPrimitive) return true; // bool, int, long, double, char, byte...
            return t == typeof(string) || t == typeof(Guid) || t == typeof(decimal)
                || t == typeof(DateTime) || t == typeof(DateTimeOffset) || t == typeof(TimeSpan);
        }
    }
}
