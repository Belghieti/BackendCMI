using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.TerminalTypes
{
    public abstract class TerminalTypeManagerBase : DomainService
    {
        protected ITerminalTypeRepository _terminalTypeRepository;

        public TerminalTypeManagerBase(ITerminalTypeRepository terminalTypeRepository)
        {
            _terminalTypeRepository = terminalTypeRepository;
        }

        public virtual async Task<TerminalType> CreateAsync(
        string name, string description, string category, string supportedOperations, string securityFeatures, string connectivityRequirements, string powerRequirements, string environmentalRequirements, string complianceStandards, bool isActive)
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), TerminalTypeConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));
            Check.NotNullOrWhiteSpace(category, nameof(category));
            Check.Length(category, nameof(category), TerminalTypeConsts.CategoryMaxLength);
            Check.NotNullOrWhiteSpace(supportedOperations, nameof(supportedOperations));
            Check.NotNullOrWhiteSpace(securityFeatures, nameof(securityFeatures));
            Check.NotNullOrWhiteSpace(connectivityRequirements, nameof(connectivityRequirements));
            Check.NotNullOrWhiteSpace(powerRequirements, nameof(powerRequirements));
            Check.NotNullOrWhiteSpace(environmentalRequirements, nameof(environmentalRequirements));
            Check.NotNullOrWhiteSpace(complianceStandards, nameof(complianceStandards));

            var terminalType = new TerminalType(
             GuidGenerator.Create(),
             name, description, category, supportedOperations, securityFeatures, connectivityRequirements, powerRequirements, environmentalRequirements, complianceStandards, isActive
             );

            return await _terminalTypeRepository.InsertAsync(terminalType);
        }

        public virtual async Task<TerminalType> UpdateAsync(
            Guid id,
            string name, string description, string category, string supportedOperations, string securityFeatures, string connectivityRequirements, string powerRequirements, string environmentalRequirements, string complianceStandards, bool isActive, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), TerminalTypeConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));
            Check.NotNullOrWhiteSpace(category, nameof(category));
            Check.Length(category, nameof(category), TerminalTypeConsts.CategoryMaxLength);
            Check.NotNullOrWhiteSpace(supportedOperations, nameof(supportedOperations));
            Check.NotNullOrWhiteSpace(securityFeatures, nameof(securityFeatures));
            Check.NotNullOrWhiteSpace(connectivityRequirements, nameof(connectivityRequirements));
            Check.NotNullOrWhiteSpace(powerRequirements, nameof(powerRequirements));
            Check.NotNullOrWhiteSpace(environmentalRequirements, nameof(environmentalRequirements));
            Check.NotNullOrWhiteSpace(complianceStandards, nameof(complianceStandards));

            var terminalType = await _terminalTypeRepository.GetAsync(id);

            terminalType.Name = name;
            terminalType.Description = description;
            terminalType.Category = category;
            terminalType.SupportedOperations = supportedOperations;
            terminalType.SecurityFeatures = securityFeatures;
            terminalType.ConnectivityRequirements = connectivityRequirements;
            terminalType.PowerRequirements = powerRequirements;
            terminalType.EnvironmentalRequirements = environmentalRequirements;
            terminalType.ComplianceStandards = complianceStandards;
            terminalType.IsActive = isActive;

            terminalType.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _terminalTypeRepository.UpdateAsync(terminalType);
        }

    }
}