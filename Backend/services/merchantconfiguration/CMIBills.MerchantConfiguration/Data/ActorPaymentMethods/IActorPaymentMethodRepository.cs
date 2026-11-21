using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.ActorPaymentMethods
{
    public partial interface IActorPaymentMethodRepository : IRepository<ActorPaymentMethod, Guid>
    {
        Task<List<ActorPaymentMethod>> GetListAsync(
            string? filterText = null,
            Guid? actorId = null,
            Guid? paymentMethodId = null,
            bool? isEnabled = null,
            string? configuration = null,
            decimal? feesOverrideMin = null,
            decimal? feesOverrideMax = null,
            string? limitsOverride = null,
            PaymentFlowType? supportedFlows = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            Guid? actorId = null,
            Guid? paymentMethodId = null,
            bool? isEnabled = null,
            string? configuration = null,
            decimal? feesOverrideMin = null,
            decimal? feesOverrideMax = null,
            string? limitsOverride = null,
            PaymentFlowType? supportedFlows = null,
            CancellationToken cancellationToken = default);
    }
}