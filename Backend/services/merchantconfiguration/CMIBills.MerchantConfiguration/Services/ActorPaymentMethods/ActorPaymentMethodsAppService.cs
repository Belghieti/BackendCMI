using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.MerchantConfiguration.ActorPaymentMethods;

namespace CMIBills.MerchantConfiguration.ActorPaymentMethods
{
    //this service is not used we move it to the payment microservice
    [RemoteService(IsEnabled = false)]
    [Authorize(MerchantConfigurationPermissions.ActorPaymentMethods.Default)]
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
            var totalCount = await _actorPaymentMethodRepository.GetCountAsync(input.FilterText, input.ActorId, input.PaymentMethodId, input.IsEnabled, input.Configuration, input.FeesOverrideMin, input.FeesOverrideMax, input.LimitsOverride, input.SupportedFlows);
            var items = await _actorPaymentMethodRepository.GetListAsync(input.FilterText, input.ActorId, input.PaymentMethodId, input.IsEnabled, input.Configuration, input.FeesOverrideMin, input.FeesOverrideMax, input.LimitsOverride, input.SupportedFlows, input.Sorting, input.MaxResultCount, input.SkipCount);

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

        [Authorize(MerchantConfigurationPermissions.ActorPaymentMethods.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _actorPaymentMethodRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.ActorPaymentMethods.Create)]
        public virtual async Task<ActorPaymentMethodDto> CreateAsync(ActorPaymentMethodCreateDto input)
        {

            var actorPaymentMethod = await _actorPaymentMethodManager.CreateAsync(
            input.ActorId, input.PaymentMethodId, input.IsEnabled, input.Configuration, input.FeesOverride, input.LimitsOverride, input.SupportedFlows
            );

            return ObjectMapper.Map<ActorPaymentMethod, ActorPaymentMethodDto>(actorPaymentMethod);
        }

        [Authorize(MerchantConfigurationPermissions.ActorPaymentMethods.Edit)]
        public virtual async Task<ActorPaymentMethodDto> UpdateAsync(Guid id, ActorPaymentMethodUpdateDto input)
        {

            var actorPaymentMethod = await _actorPaymentMethodManager.UpdateAsync(
            id,
            input.ActorId, input.PaymentMethodId, input.IsEnabled, input.Configuration, input.FeesOverride, input.LimitsOverride, input.SupportedFlows, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<ActorPaymentMethod, ActorPaymentMethodDto>(actorPaymentMethod);
        }
    }
}