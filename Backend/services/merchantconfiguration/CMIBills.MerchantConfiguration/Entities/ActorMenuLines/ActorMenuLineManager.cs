using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Services;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    public abstract class ActorMenuLineManagerBase : DomainService
    {
        protected IActorMenuLineRepository _actorMenuLineRepository;

        public ActorMenuLineManagerBase(IActorMenuLineRepository actorMenuLineRepository)
        {
            _actorMenuLineRepository = actorMenuLineRepository;
        }

        public virtual async Task<ActorMenuLine> CreateAsync(
            Guid actorId, int menuLineId, bool isEnabled, ActorType actorType, Guid? actorTypeId = null)
        {
            // Friendly duplicate check on the sparse (ActorId, MenuLineId) grain. GetCountAsync applies
            // ABP's soft-delete filter, so this only trips on a LIVE row — a soft-deleted override can be
            // re-created (the DB unique index is filtered on IsDeleted = false, see A1).
            var alreadyExists = await _actorMenuLineRepository.GetCountAsync(actorId: actorId, menuLineId: menuLineId) > 0;
            if (alreadyExists)
            {
                throw new BusinessException(MerchantConfigurationDomainErrorCodes.DuplicateActorMenuLine)
                    .WithData("ActorId", actorId)
                    .WithData("MenuLineId", menuLineId);
            }

            var actorMenuLine = new ActorMenuLine(
                GuidGenerator.Create(),
                actorId, menuLineId, isEnabled, actorType, actorTypeId
            );

            return await _actorMenuLineRepository.InsertAsync(actorMenuLine);
        }

        public virtual async Task<ActorMenuLine> UpdateAsync(
            Guid id,
            Guid actorId, int menuLineId, bool isEnabled, ActorType actorType, Guid? actorTypeId = null, [CanBeNull] string? concurrencyStamp = null)
        {
            var actorMenuLine = await _actorMenuLineRepository.GetAsync(id);

            actorMenuLine.ActorId = actorId;
            actorMenuLine.MenuLineId = menuLineId;
            actorMenuLine.IsEnabled = isEnabled;
            actorMenuLine.ActorType = actorType;
            actorMenuLine.ActorTypeId = actorTypeId;

            actorMenuLine.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _actorMenuLineRepository.UpdateAsync(actorMenuLine);
        }
    }
}
