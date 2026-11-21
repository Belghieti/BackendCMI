using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.PaymentModes
{
    public partial interface IPaymentModesAppService : IApplicationService
    {

        Task<PagedResultDto<PaymentModeDto>> GetListAsync(GetPaymentModesInput input);

        Task<PaymentModeDto> GetAsync(int id);

        Task DeleteAsync(int id);

        Task<PaymentModeDto> CreateAsync(PaymentModeCreateDto input);

        Task<PaymentModeDto> UpdateAsync(int id, PaymentModeUpdateDto input);
    }
}