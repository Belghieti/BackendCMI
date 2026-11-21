using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.ActorPaymentMethods
{
    public abstract class ActorPaymentMethodManagerBase : DomainService
    {
        protected IActorPaymentMethodRepository _actorPaymentMethodRepository;

        public ActorPaymentMethodManagerBase(IActorPaymentMethodRepository actorPaymentMethodRepository)
        {
            _actorPaymentMethodRepository = actorPaymentMethodRepository;
        }

        public virtual async Task<ActorPaymentMethod> CreateAsync(
        Guid actorId, Guid paymentMethodId, bool isEnabled, string configuration, decimal feesOverride, string limitsOverride, PaymentFlowType? supportedFlows = null)
        {
            Check.NotNullOrWhiteSpace(configuration, nameof(configuration));
            Check.NotNullOrWhiteSpace(limitsOverride, nameof(limitsOverride));

            var actorPaymentMethod = new ActorPaymentMethod(
             GuidGenerator.Create(),
             actorId, paymentMethodId, isEnabled, configuration, feesOverride, limitsOverride, supportedFlows
             );

            return await _actorPaymentMethodRepository.InsertAsync(actorPaymentMethod);
        }

        public virtual async Task<ActorPaymentMethod> UpdateAsync(
            Guid id,
            Guid actorId, Guid paymentMethodId, bool isEnabled, string configuration, decimal feesOverride, string limitsOverride, PaymentFlowType? supportedFlows = null, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(configuration, nameof(configuration));
            Check.NotNullOrWhiteSpace(limitsOverride, nameof(limitsOverride));

            var actorPaymentMethod = await _actorPaymentMethodRepository.GetAsync(id);

            actorPaymentMethod.ActorId = actorId;
            actorPaymentMethod.PaymentMethodId = paymentMethodId;
            actorPaymentMethod.IsEnabled = isEnabled;
            actorPaymentMethod.Configuration = configuration;
            actorPaymentMethod.FeesOverride = feesOverride;
            actorPaymentMethod.LimitsOverride = limitsOverride;
            actorPaymentMethod.SupportedFlows = supportedFlows;

            actorPaymentMethod.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _actorPaymentMethodRepository.UpdateAsync(actorPaymentMethod);
        }

    }
}