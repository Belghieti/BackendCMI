using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;
using JetBrains.Annotations;

using Volo.Abp;

namespace CMIBills.Payment.PaymentMethods
{
    public abstract class PaymentMethodBase : FullAuditedAggregateRoot<Guid>, IMultiTenant
    {
        public virtual Guid? TenantId { get; set; }

        [NotNull]
        public virtual string Name { get; set; }

        [NotNull]
        public virtual string Code { get; set; }

        [NotNull]
        public virtual string Description { get; set; }

        [NotNull]
        public virtual string Provider { get; set; }

        public virtual bool IsActive { get; set; }

        public virtual decimal MinAmount { get; set; }

        public virtual decimal MaxAmount { get; set; }

        public virtual decimal TransactionFee { get; set; }

        [NotNull]
        public virtual string SupportedCurrencies { get; set; }

        [NotNull]
        public virtual string RequiredFields { get; set; }

        [NotNull]
        public virtual string Configuration { get; set; }

        [NotNull]
        public virtual string ApiEndpoint { get; set; }

        public virtual bool TestMode { get; set; }

        public virtual int Priority { get; set; }

        [NotNull]
        public virtual string IconUrl { get; set; }

        protected PaymentMethodBase()
        {

        }

        public PaymentMethodBase(Guid id, string name, string code, string description, string provider, bool isActive, decimal minAmount, decimal maxAmount, decimal transactionFee, string supportedCurrencies, string requiredFields, string configuration, string apiEndpoint, bool testMode, int priority, string iconUrl)
        {

            Id = id;
            Check.NotNull(name, nameof(name));
            Check.Length(name, nameof(name), PaymentMethodConsts.NameMaxLength, 0);
            Check.NotNull(code, nameof(code));
            Check.Length(code, nameof(code), PaymentMethodConsts.CodeMaxLength, 0);
            Check.NotNull(description, nameof(description));
            Check.NotNull(provider, nameof(provider));
            Check.Length(provider, nameof(provider), PaymentMethodConsts.ProviderMaxLength, 0);
            Check.NotNull(supportedCurrencies, nameof(supportedCurrencies));
            Check.NotNull(requiredFields, nameof(requiredFields));
            Check.NotNull(configuration, nameof(configuration));
            Check.NotNull(apiEndpoint, nameof(apiEndpoint));
            Check.Length(apiEndpoint, nameof(apiEndpoint), PaymentMethodConsts.ApiEndpointMaxLength, 0);
            Check.NotNull(iconUrl, nameof(iconUrl));
            Check.Length(iconUrl, nameof(iconUrl), PaymentMethodConsts.IconUrlMaxLength, 0);
            Name = name;
            Code = code;
            Description = description;
            Provider = provider;
            IsActive = isActive;
            MinAmount = minAmount;
            MaxAmount = maxAmount;
            TransactionFee = transactionFee;
            SupportedCurrencies = supportedCurrencies;
            RequiredFields = requiredFields;
            Configuration = configuration;
            ApiEndpoint = apiEndpoint;
            TestMode = testMode;
            Priority = priority;
            IconUrl = iconUrl;
        }

    }
}