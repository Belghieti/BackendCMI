using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.Payment.Permissions;
using CMIBills.Payment.ActorPaymentMethods;

namespace CMIBills.Payment.ActorPaymentMethods
{

    [Authorize(PaymentPermissions.ActorPaymentMethods.Default)]
    [IgnoreAntiforgeryToken]
    public abstract class ActorPaymentMethodsAppServiceBase : ApplicationService
    {

        protected IActorPaymentMethodRepository _actorPaymentMethodRepository;
        protected ActorPaymentMethodManager _actorPaymentMethodManager;

        public ActorPaymentMethodsAppServiceBase(IActorPaymentMethodRepository actorPaymentMethodRepository, ActorPaymentMethodManager actorPaymentMethodManager)
        {

            _actorPaymentMethodRepository = actorPaymentMethodRepository;
            _actorPaymentMethodManager = actorPaymentMethodManager;

        }

        public virtual async Task<PagedResultDto<ActorPaymentMethodDto>> GetListAsync(GetActorPaymentMethodsInput input)
        {
            var totalCount = await _actorPaymentMethodRepository.GetCountAsync(input.FilterText, input.ActorId, input.PaymentMethodId, input.IsEnabled, input.Configuration, input.FeesOverrideMin, input.FeesOverrideMax, input.LimitsOverride, input.SupportedPaymentFlows);
            var items = await _actorPaymentMethodRepository.GetListAsync(input.FilterText, input.ActorId, input.PaymentMethodId, input.IsEnabled, input.Configuration, input.FeesOverrideMin, input.FeesOverrideMax, input.LimitsOverride, input.SupportedPaymentFlows, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<ActorPaymentMethodDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<ActorPaymentMethod>, List<ActorPaymentMethodDto>>(items)
            };
        }

        public virtual async Task<ActorPaymentMethodDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<ActorPaymentMethod, ActorPaymentMethodDto>(await _actorPaymentMethodRepository.GetAsync(id));
        }

        [Authorize(PaymentPermissions.ActorPaymentMethods.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _actorPaymentMethodRepository.DeleteAsync(id);
        }

        [Authorize(PaymentPermissions.ActorPaymentMethods.Create)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<ActorPaymentMethodDto> CreateAsync(ActorPaymentMethodCreateDto input)
        {

            var actorPaymentMethod = await _actorPaymentMethodManager.CreateAsync(
            input.ActorId, input.PaymentMethodId, input.IsEnabled, input.FeesOverride, input.Configuration, input.LimitsOverride, input.SupportedPaymentFlows
            );

            return ObjectMapper.Map<ActorPaymentMethod, ActorPaymentMethodDto>(actorPaymentMethod);
        }

        [Authorize(PaymentPermissions.ActorPaymentMethods.Edit)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<ActorPaymentMethodDto> UpdateAsync(Guid id, ActorPaymentMethodUpdateDto input)
        {

            var actorPaymentMethod = await _actorPaymentMethodManager.UpdateAsync(
            id,
            input.ActorId, input.PaymentMethodId, input.IsEnabled, input.FeesOverride, input.Configuration, input.LimitsOverride, input.SupportedPaymentFlows, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<ActorPaymentMethod, ActorPaymentMethodDto>(actorPaymentMethod);
        }
    }
}