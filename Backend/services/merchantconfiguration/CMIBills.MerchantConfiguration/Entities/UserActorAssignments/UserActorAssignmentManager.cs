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

namespace CMIBills.MerchantConfiguration.UserActorAssignments
{
    public abstract class UserActorAssignmentManagerBase : DomainService
    {
        protected IUserActorAssignmentRepository _userActorAssignmentRepository;

        public UserActorAssignmentManagerBase(IUserActorAssignmentRepository userActorAssignmentRepository)
        {
            _userActorAssignmentRepository = userActorAssignmentRepository;
        }

        public virtual async Task<UserActorAssignment> CreateAsync(
        Guid userId, Guid actorId, ActorType assignedActorType, bool isActive, Guid? assignedBy = null, DateTime? expiresAt = null, string? reason = null)
        {
            Check.NotNull(assignedActorType, nameof(assignedActorType));

            var userActorAssignment = new UserActorAssignment(
             GuidGenerator.Create(),
             userId, actorId, assignedActorType, isActive, assignedBy, expiresAt, reason
             );

            return await _userActorAssignmentRepository.InsertAsync(userActorAssignment);
        }

        public virtual async Task<UserActorAssignment> UpdateAsync(
            Guid id,
            Guid userId, Guid actorId, ActorType assignedActorType, bool isActive, Guid? assignedBy = null, DateTime? expiresAt = null, string? reason = null, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNull(assignedActorType, nameof(assignedActorType));

            var userActorAssignment = await _userActorAssignmentRepository.GetAsync(id);

            userActorAssignment.UserId = userId;
            userActorAssignment.ActorId = actorId;
            userActorAssignment.AssignedActorType = assignedActorType;
            userActorAssignment.IsActive = isActive;
            userActorAssignment.AssignedBy = assignedBy;
            userActorAssignment.ExpiresAt = expiresAt;
            userActorAssignment.Reason = reason;

            userActorAssignment.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _userActorAssignmentRepository.UpdateAsync(userActorAssignment);
        }

    }
}