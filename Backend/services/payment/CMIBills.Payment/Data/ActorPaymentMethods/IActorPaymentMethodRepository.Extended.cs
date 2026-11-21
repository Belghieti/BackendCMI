using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.PaymentMethods;

namespace CMIBills.Payment.ActorPaymentMethods
{
    public partial interface IActorPaymentMethodRepository
    {
        // W4 actor-scoping overloads (MANAGEMENT list/count). A null actorScope leaves the query unscoped;
        // a concrete set narrows rows to ActorId ∈ actorScope, pushed down as SQL IN.
        Task<List<ActorPaymentMethod>> GetListAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? actorId = null,
            Guid? paymentMethodId = null,
            bool? isEnabled = null,
            string? configuration = null,
            decimal? feesOverrideMin = null,
            decimal? feesOverrideMax = null,
            string? limitsOverride = null,
            PaymentFlowType? supportedPaymentFlows = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default);

        Task<long> GetCountAsync(
            IReadOnlyCollection<Guid>? actorScope,
            string? filterText = null,
            Guid? actorId = null,
            Guid? paymentMethodId = null,
            bool? isEnabled = null,
            string? configuration = null,
            decimal? feesOverrideMin = null,
            decimal? feesOverrideMax = null,
            string? limitsOverride = null,
            PaymentFlowType? supportedPaymentFlows = null,
            CancellationToken cancellationToken = default);

        Task<List<PaymentMethod>> GetEnabledMethodsByActorIdAsync(Guid actorId);
        Task<List<PaymentMethod>> GetEnabledMethodsByActorIdAndFlowTypeAsync(Guid actorId, PaymentFlowType flowType);


        Task<List<PaymentMethod>> GetEnabledMethodsByActorHierarchyAsync(
            ActorType startType,
            Guid? terminalId,
            Guid? pdvId,
            Guid? operatorId,
            PaymentFlowType flowType);
        Task<PaymentMethod?> FindMethodByCodeAndActorHierarchyAsync(
            string code,
            ActorType startType,
            Guid? terminalId,
            Guid? pdvId,
            Guid? operatorId,
            PaymentFlowType flowType);
    }
}