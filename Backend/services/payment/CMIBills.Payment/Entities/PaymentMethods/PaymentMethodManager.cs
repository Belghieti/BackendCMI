using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace CMIBills.Payment.PaymentMethods
{
    public abstract class PaymentMethodManagerBase : DomainService
    {
        protected IPaymentMethodRepository _paymentMethodRepository;

        public PaymentMethodManagerBase(IPaymentMethodRepository paymentMethodRepository)
        {
            _paymentMethodRepository = paymentMethodRepository;
        }

        public virtual async Task<PaymentMethod> CreateAsync(
        string name, string code, string description, string provider, bool isActive, decimal minAmount, decimal maxAmount, decimal transactionFee, string supportedCurrencies, string requiredFields, string configuration, string apiEndpoint, bool testMode, int priority, string iconUrl)
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), PaymentMethodConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.Length(code, nameof(code), PaymentMethodConsts.CodeMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));
            Check.NotNullOrWhiteSpace(provider, nameof(provider));
            Check.Length(provider, nameof(provider), PaymentMethodConsts.ProviderMaxLength);
            Check.NotNullOrWhiteSpace(supportedCurrencies, nameof(supportedCurrencies));
            Check.NotNullOrWhiteSpace(requiredFields, nameof(requiredFields));
            Check.NotNullOrWhiteSpace(configuration, nameof(configuration));
            Check.NotNullOrWhiteSpace(apiEndpoint, nameof(apiEndpoint));
            Check.Length(apiEndpoint, nameof(apiEndpoint), PaymentMethodConsts.ApiEndpointMaxLength);
            Check.NotNullOrWhiteSpace(iconUrl, nameof(iconUrl));
            Check.Length(iconUrl, nameof(iconUrl), PaymentMethodConsts.IconUrlMaxLength);

            var paymentMethod = new PaymentMethod(
             GuidGenerator.Create(),
             name, code, description, provider, isActive, minAmount, maxAmount, transactionFee, supportedCurrencies, requiredFields, configuration, apiEndpoint, testMode, priority, iconUrl
             );

            return await _paymentMethodRepository.InsertAsync(paymentMethod);
        }

        public virtual async Task<PaymentMethod> UpdateAsync(
            Guid id,
            string name, string code, string description, string provider, bool isActive, decimal minAmount, decimal maxAmount, decimal transactionFee, string supportedCurrencies, string requiredFields, string configuration, string apiEndpoint, bool testMode, int priority, string iconUrl
        )
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), PaymentMethodConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.Length(code, nameof(code), PaymentMethodConsts.CodeMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));
            Check.NotNullOrWhiteSpace(provider, nameof(provider));
            Check.Length(provider, nameof(provider), PaymentMethodConsts.ProviderMaxLength);
            Check.NotNullOrWhiteSpace(supportedCurrencies, nameof(supportedCurrencies));
            Check.NotNullOrWhiteSpace(requiredFields, nameof(requiredFields));
            Check.NotNullOrWhiteSpace(configuration, nameof(configuration));
            Check.NotNullOrWhiteSpace(apiEndpoint, nameof(apiEndpoint));
            Check.Length(apiEndpoint, nameof(apiEndpoint), PaymentMethodConsts.ApiEndpointMaxLength);
            Check.NotNullOrWhiteSpace(iconUrl, nameof(iconUrl));
            Check.Length(iconUrl, nameof(iconUrl), PaymentMethodConsts.IconUrlMaxLength);

            var paymentMethod = await _paymentMethodRepository.GetAsync(id);

            paymentMethod.Name = name;
            paymentMethod.Code = code;
            paymentMethod.Description = description;
            paymentMethod.Provider = provider;
            paymentMethod.IsActive = isActive;
            paymentMethod.MinAmount = minAmount;
            paymentMethod.MaxAmount = maxAmount;
            paymentMethod.TransactionFee = transactionFee;
            paymentMethod.SupportedCurrencies = supportedCurrencies;
            paymentMethod.RequiredFields = requiredFields;
            paymentMethod.Configuration = configuration;
            paymentMethod.ApiEndpoint = apiEndpoint;
            paymentMethod.TestMode = testMode;
            paymentMethod.Priority = priority;
            paymentMethod.IconUrl = iconUrl;

            return await _paymentMethodRepository.UpdateAsync(paymentMethod);
        }

    }
}