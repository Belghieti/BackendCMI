// ---------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — ActorContextService.HasActorAccess.
//
// DeclarePaymentAsync (PaymentsAppService.Extended.cs:1536) calls
//     _actorContextService.HasActorAccess(operatorEntity.ActorId, pdvEntity.ActorId, terminalActorId)
// immediately after resolving the three entities, which READS like the operator <-> PDV binding check
// the declarative flow is missing. It is not one: the call only asks whether the CALLER's own claim
// list covers the ids, and for an Operator-scoped caller the pdvId argument is not consulted at all.
//
// That is why AquereurIdFlowDerivationCharacterizationTests can allow this check and still observe a
// body-supplied operator code signing the outbound call.
//
// These tests describe CURRENT behaviour and are expected to be GREEN.
// ---------------------------------------------------------------------------------------------

using System;
using System.Security.Claims;
using CMIBills.Shared.Authorization.Dtos;
using CMIBills.Shared.Authorization.Enums;
using CMIBills.Shared.Authorization.Services;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp.Users;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class HasActorAccessCharacterizationTests
    {
        [Fact]
        public void Characterization_HasActorAccess_SuperAdmin_ReturnsTrueForAnyCombination()
        {
            var service = NewActorContextService(
                roles: new[] { "superadmin" },
                assignedActorType: null,
                operatorIds: null);

            service.HasActorAccess(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()).ShouldBeTrue();
            service.IsSuperAdmin().ShouldBeTrue();
        }

        [Theory]
        [InlineData("admin")]
        [InlineData("AdminCMI")]
        [InlineData("superadmin")]
        public void Characterization_HasActorAccess_AdminRoles_ShortCircuitToTrue(string role)
        {
            var service = NewActorContextService(
                roles: new[] { role },
                assignedActorType: null,
                operatorIds: null);

            service.HasActorAccess(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()).ShouldBeTrue();
        }

        [Fact]
        public void Characterization_HasActorAccess_OperatorCaller_OnlyTestsItsOwnClaimList_NotTheOperatorPdvBinding()
        {
            // The caller is scoped to operator O. It asks for (O, someUnrelatedPdv, someUnrelatedTerminal)
            // and gets TRUE — the pdvId argument is not even looked at for an Operator-typed caller.
            // That is why this call can never detect an operator <-> PDV mismatch.
            var operatorId = Guid.NewGuid();

            var service = NewActorContextService(
                roles: new[] { "manager" },
                assignedActorType: ActorType.Operator,
                operatorIds: new[] { operatorId });

            service.HasActorAccess(operatorId, Guid.NewGuid(), Guid.NewGuid()).ShouldBeTrue();
            service.HasActorAccess(operatorId, null, null).ShouldBeTrue();
        }

        [Fact]
        public void Characterization_HasActorAccess_OperatorCaller_OutsideItsOwnClaimList_ReturnsFalse()
        {
            var service = NewActorContextService(
                roles: new[] { "manager" },
                assignedActorType: ActorType.Operator,
                operatorIds: new[] { Guid.NewGuid() });

            service.HasActorAccess(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()).ShouldBeFalse();
        }

        private static ActorContextService NewActorContextService(
            string[] roles,
            ActorType? assignedActorType,
            Guid[]? operatorIds)
        {
            var currentUser = Substitute.For<ICurrentUser>();
            currentUser.IsAuthenticated.Returns(true);
            currentUser.Id.Returns(Guid.NewGuid());
            currentUser.Roles.Returns(roles);

            currentUser.FindClaim(Arg.Any<string>()).Returns((Claim?)null);

            if (assignedActorType.HasValue)
            {
                currentUser
                    .FindClaim(ActorClaimTypes.AssignedActorType)
                    .Returns(new Claim(ActorClaimTypes.AssignedActorType, assignedActorType.Value.ToString()));
            }

            if (operatorIds != null)
            {
                currentUser
                    .FindClaim(ActorClaimTypes.OperatorIds)
                    .Returns(new Claim(ActorClaimTypes.OperatorIds, string.Join(",", operatorIds)));
            }

            return new ActorContextService(currentUser, NullLogger<ActorContextService>.Instance);
        }
    }
}
