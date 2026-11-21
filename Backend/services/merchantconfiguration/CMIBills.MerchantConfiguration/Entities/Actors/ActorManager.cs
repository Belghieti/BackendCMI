using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.Actors
{
    public abstract class ActorManagerBase : DomainService
    {
        protected IActorRepository _actorRepository;

        public ActorManagerBase(IActorRepository actorRepository)
        {
            _actorRepository = actorRepository;
        }

        public virtual async Task<Actor> CreateAsync(
        string name, string code, string description, bool isActive, Guid actorTypeId)
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), ActorConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.Length(code, nameof(code), ActorConsts.CodeMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));

            // F-34: enforce Code uniqueness within the actor type. A duplicate code silently breaks
            // code-based resolution (GetByCode / gRPC lookups) and the actor hierarchy. Checked here so
            // every create path (Operator/PDV/Biller with-actor) is covered in one place.
            if (await _actorRepository.FindAsync(a => a.Code == code && a.ActorTypeId == actorTypeId) != null)
            {
                throw new UserFriendlyException($"An actor with code '{code}' already exists for this type.");
            }

            var actor = new Actor(
             GuidGenerator.Create(),
             name, code, description, isActive, actorTypeId
             );

            return await _actorRepository.InsertAsync(actor);
        }

        public virtual async Task<Actor> UpdateAsync(
            Guid id,
            string name, string code, string description, bool isActive, Guid actorTypeId, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), ActorConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.Length(code, nameof(code), ActorConsts.CodeMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));

            var actor = await _actorRepository.GetAsync(id);

            actor.Name = name;
            actor.Code = code;
            actor.Description = description;
            actor.IsActive = isActive;
            actor.ActorTypeId = actorTypeId;

            actor.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _actorRepository.UpdateAsync(actor);
        }

    }
}