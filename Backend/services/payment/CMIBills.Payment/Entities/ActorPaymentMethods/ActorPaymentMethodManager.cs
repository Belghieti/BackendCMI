using CMIBills.Payment.Enums.Payments;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.Payment.ActorPaymentMethods
{
    public abstract class ActorPaymentMethodManagerBase : DomainService
    {
        protected IActorPaymentMethodRepository _actorPaymentMethodRepository;

        public ActorPaymentMethodManagerBase(IActorPaymentMethodRepository actorPaymentMethodRepository)
        {
            _actorPaymentMethodRepository = actorPaymentMethodRepository;
        }

        public virtual async Task<ActorPaymentMethod> CreateAsync(
        Guid actorId, Guid paymentMethodId, bool isEnabled, decimal feesOverride, string? configuration = null, string? limitsOverride = null, PaymentFlowType? supportedPaymentFlows = null)
        {

            var actorPaymentMethod = new ActorPaymentMethod(
             GuidGenerator.Create(),
             actorId, paymentMethodId, isEnabled, feesOverride, configuration, limitsOverride, supportedPaymentFlows
             );

            return await _actorPaymentMethodRepository.InsertAsync(actorPaymentMethod);
        }

        public virtual async Task<ActorPaymentMethod> UpdateAsync(
            Guid id,
            Guid actorId, Guid paymentMethodId, bool isEnabled, decimal feesOverride, string? configuration = null, string? limitsOverride = null, PaymentFlowType? supportedPaymentFlows = null, [CanBeNull] string? concurrencyStamp = null
        )
        {

            var actorPaymentMethod = await _actorPaymentMethodRepository.GetAsync(id);

            actorPaymentMethod.ActorId = actorId;
            actorPaymentMethod.PaymentMethodId = paymentMethodId;
            actorPaymentMethod.IsEnabled = isEnabled;
            actorPaymentMethod.FeesOverride = feesOverride;
            actorPaymentMethod.Configuration = configuration;
            actorPaymentMethod.LimitsOverride = limitsOverride;
            actorPaymentMethod.SupportedPaymentFlows = supportedPaymentFlows;

            actorPaymentMethod.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _actorPaymentMethodRepository.UpdateAsync(actorPaymentMethod);
        }

    }
}