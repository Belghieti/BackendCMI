using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.PaymentMethods
{
    public partial interface IPaymentMethodsAppService : IApplicationService
    {

        Task<PagedResultDto<PaymentMethodDto>> GetListAsync(GetPaymentMethodsInput input);

        Task<PaymentMethodDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<PaymentMethodDto> CreateAsync(PaymentMethodCreateDto input);

        Task<PaymentMethodDto> UpdateAsync(Guid id, PaymentMethodUpdateDto input);
    }
}