using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.ActorPaymentMethods
{
    public partial interface IActorPaymentMethodsAppService : IApplicationService
    {

        Task<PagedResultDto<ActorPaymentMethodDto>> GetListAsync(GetActorPaymentMethodsInput input);

        Task<ActorPaymentMethodDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<ActorPaymentMethodDto> CreateAsync(ActorPaymentMethodCreateDto input);

        Task<ActorPaymentMethodDto> UpdateAsync(Guid id, ActorPaymentMethodUpdateDto input);
    }
}