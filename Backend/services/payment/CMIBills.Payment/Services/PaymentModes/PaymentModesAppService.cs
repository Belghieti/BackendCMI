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
using CMIBills.Payment.Permissions;
using CMIBills.Payment.PaymentModes;

namespace CMIBills.Payment.PaymentModes
{

    [Authorize(PaymentPermissions.PaymentModes.Default)]
    public abstract class PaymentModesAppServiceBase : ApplicationService
    {

        protected IPaymentModeRepository _paymentModeRepository;
        protected PaymentModeManager _paymentModeManager;

        public PaymentModesAppServiceBase(IPaymentModeRepository paymentModeRepository, PaymentModeManager paymentModeManager)
        {

            _paymentModeRepository = paymentModeRepository;
            _paymentModeManager = paymentModeManager;

        }

        public virtual async Task<PagedResultDto<PaymentModeDto>> GetListAsync(GetPaymentModesInput input)
        {
            var totalCount = await _paymentModeRepository.GetCountAsync(input.FilterText, input.Code, input.Name, input.Description, input.IsActive);
            var items = await _paymentModeRepository.GetListAsync(input.FilterText, input.Code, input.Name, input.Description, input.IsActive, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<PaymentModeDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<PaymentMode>, List<PaymentModeDto>>(items)
            };
        }

        public virtual async Task<PaymentModeDto> GetAsync(int id)
        {
            return ObjectMapper.Map<PaymentMode, PaymentModeDto>(await _paymentModeRepository.GetAsync(id));
        }

        [Authorize(PaymentPermissions.PaymentModes.Delete)]
        public virtual async Task DeleteAsync(int id)
        {
            await _paymentModeRepository.DeleteAsync(id);
        }

        [Authorize(PaymentPermissions.PaymentModes.Create)]
        public virtual async Task<PaymentModeDto> CreateAsync(PaymentModeCreateDto input)
        {

            var paymentMode = await _paymentModeManager.CreateAsync(
            input.Code, input.IsActive, input.Name, input.Description
            );

            return ObjectMapper.Map<PaymentMode, PaymentModeDto>(paymentMode);
        }

        [Authorize(PaymentPermissions.PaymentModes.Edit)]
        public virtual async Task<PaymentModeDto> UpdateAsync(int id, PaymentModeUpdateDto input)
        {

            var paymentMode = await _paymentModeManager.UpdateAsync(
            id,
            input.Code, input.IsActive, input.Name, input.Description, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<PaymentMode, PaymentModeDto>(paymentMode);
        }
    }
}