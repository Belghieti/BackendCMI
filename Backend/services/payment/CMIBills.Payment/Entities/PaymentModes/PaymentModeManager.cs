using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.Payment.PaymentModes
{
    public abstract class PaymentModeManagerBase : DomainService
    {
        protected IPaymentModeRepository _paymentModeRepository;

        public PaymentModeManagerBase(IPaymentModeRepository paymentModeRepository)
        {
            _paymentModeRepository = paymentModeRepository;
        }

        public virtual async Task<PaymentMode> CreateAsync(
        string code, bool isActive, string? name = null, string? description = null)
        {
            Check.NotNullOrWhiteSpace(code, nameof(code));

            var paymentMode = new PaymentMode(

             code, isActive, name, description
             );

            return await _paymentModeRepository.InsertAsync(paymentMode);
        }

        public virtual async Task<PaymentMode> UpdateAsync(
            int id,
            string code, bool isActive, string? name = null, string? description = null, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(code, nameof(code));

            var paymentMode = await _paymentModeRepository.GetAsync(id);

            paymentMode.Code = code;
            paymentMode.IsActive = isActive;
            paymentMode.Name = name;
            paymentMode.Description = description;

            paymentMode.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _paymentModeRepository.UpdateAsync(paymentMode);
        }

    }
}