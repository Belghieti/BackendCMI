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
using CMIBills.Payment.PaymentMethods;

namespace CMIBills.Payment.PaymentMethods
{

    [Authorize(PaymentPermissions.PaymentMethods.Default)]
    [IgnoreAntiforgeryToken]
    public abstract class PaymentMethodsAppServiceBase : ApplicationService
    {

        protected IPaymentMethodRepository _paymentMethodRepository;
        protected PaymentMethodManager _paymentMethodManager;

        public PaymentMethodsAppServiceBase(IPaymentMethodRepository paymentMethodRepository, PaymentMethodManager paymentMethodManager)
        {

            _paymentMethodRepository = paymentMethodRepository;
            _paymentMethodManager = paymentMethodManager;

        }

        public virtual async Task<PagedResultDto<PaymentMethodDto>> GetListAsync(GetPaymentMethodsInput input)
        {
            var totalCount = await _paymentMethodRepository.GetCountAsync(input.FilterText, input.Name, input.Code, input.Description, input.Provider, input.IsActive, input.MinAmountMin, input.MinAmountMax, input.MaxAmountMin, input.MaxAmountMax, input.TransactionFeeMin, input.TransactionFeeMax, input.SupportedCurrencies, input.RequiredFields, input.Configuration, input.ApiEndpoint, input.TestMode, input.PriorityMin, input.PriorityMax, input.IconUrl);
            var items = await _paymentMethodRepository.GetListAsync(input.FilterText, input.Name, input.Code, input.Description, input.Provider, input.IsActive, input.MinAmountMin, input.MinAmountMax, input.MaxAmountMin, input.MaxAmountMax, input.TransactionFeeMin, input.TransactionFeeMax, input.SupportedCurrencies, input.RequiredFields, input.Configuration, input.ApiEndpoint, input.TestMode, input.PriorityMin, input.PriorityMax, input.IconUrl, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<PaymentMethodDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<PaymentMethod>, List<PaymentMethodDto>>(items)
            };
        }

        public virtual async Task<PaymentMethodDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<PaymentMethod, PaymentMethodDto>(await _paymentMethodRepository.GetAsync(id));
        }

        [Authorize(PaymentPermissions.PaymentMethods.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _paymentMethodRepository.DeleteAsync(id);
        }

        [Authorize(PaymentPermissions.PaymentMethods.Create)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<PaymentMethodDto> CreateAsync(PaymentMethodCreateDto input)
        {

            var paymentMethod = await _paymentMethodManager.CreateAsync(
            input.Name, input.Code, input.Description, input.Provider, input.IsActive, input.MinAmount, input.MaxAmount, input.TransactionFee, input.SupportedCurrencies, input.RequiredFields, input.Configuration, input.ApiEndpoint, input.TestMode, input.Priority, input.IconUrl
            );

            return ObjectMapper.Map<PaymentMethod, PaymentMethodDto>(paymentMethod);
        }

        [Authorize(PaymentPermissions.PaymentMethods.Edit)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<PaymentMethodDto> UpdateAsync(Guid id, PaymentMethodUpdateDto input)
        {

            var paymentMethod = await _paymentMethodManager.UpdateAsync(
            id,
            input.Name, input.Code, input.Description, input.Provider, input.IsActive, input.MinAmount, input.MaxAmount, input.TransactionFee, input.SupportedCurrencies, input.RequiredFields, input.Configuration, input.ApiEndpoint, input.TestMode, input.Priority, input.IconUrl
            );

            return ObjectMapper.Map<PaymentMethod, PaymentMethodDto>(paymentMethod);
        }
    }
}