using CMIBills.Payment.Enums.Actors;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.Payment.ActorPaymentModes
{
    public abstract class ActorPaymentModeManagerBase : DomainService
    {
        protected IActorPaymentModeRepository _actorPaymentModeRepository;

        public ActorPaymentModeManagerBase(IActorPaymentModeRepository actorPaymentModeRepository)
        {
            _actorPaymentModeRepository = actorPaymentModeRepository;
        }

        public virtual async Task<ActorPaymentMode> CreateAsync(
        Guid actorId, int paymentModeId, bool isEnabled, ActorType actorType, Guid? actorTypeId = null)
        {
            Check.NotNull(actorType, nameof(actorType));

            var actorPaymentMode = new ActorPaymentMode(
             GuidGenerator.Create(),
             actorId, paymentModeId, isEnabled, actorType, actorTypeId
             );

            return await _actorPaymentModeRepository.InsertAsync(actorPaymentMode);
        }

        public virtual async Task<ActorPaymentMode> UpdateAsync(
            Guid id,
            Guid actorId, int paymentModeId, bool isEnabled, ActorType actorType, Guid? actorTypeId = null, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNull(actorType, nameof(actorType));

            var actorPaymentMode = await _actorPaymentModeRepository.GetAsync(id);

            actorPaymentMode.ActorId = actorId;
            actorPaymentMode.PaymentModeId = paymentModeId;
            actorPaymentMode.IsEnabled = isEnabled;
            actorPaymentMode.ActorType = actorType;
            actorPaymentMode.ActorTypeId = actorTypeId;

            actorPaymentMode.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _actorPaymentModeRepository.UpdateAsync(actorPaymentMode);
        }

    }
}