using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.TerminalCapacities
{
    public abstract class TerminalCapacityManagerBase : DomainService
    {
        protected ITerminalCapacityRepository _terminalCapacityRepository;

        public TerminalCapacityManagerBase(ITerminalCapacityRepository terminalCapacityRepository)
        {
            _terminalCapacityRepository = terminalCapacityRepository;
        }

        public virtual async Task<TerminalCapacity> CreateAsync(
        string name, string description, string capacityType, long maxValue, string unit, string measurementMethod, long benchmarkValue, bool isActive)
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), TerminalCapacityConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));
            Check.NotNullOrWhiteSpace(capacityType, nameof(capacityType));
            Check.Length(capacityType, nameof(capacityType), TerminalCapacityConsts.CapacityTypeMaxLength);
            Check.NotNullOrWhiteSpace(unit, nameof(unit));
            Check.Length(unit, nameof(unit), TerminalCapacityConsts.UnitMaxLength);
            Check.NotNullOrWhiteSpace(measurementMethod, nameof(measurementMethod));
            Check.Length(measurementMethod, nameof(measurementMethod), TerminalCapacityConsts.MeasurementMethodMaxLength);

            var terminalCapacity = new TerminalCapacity(
             GuidGenerator.Create(),
             name, description, capacityType, maxValue, unit, measurementMethod, benchmarkValue, isActive
             );

            return await _terminalCapacityRepository.InsertAsync(terminalCapacity);
        }

        public virtual async Task<TerminalCapacity> UpdateAsync(
            Guid id,
            string name, string description, string capacityType, long maxValue, string unit, string measurementMethod, long benchmarkValue, bool isActive, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), TerminalCapacityConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));
            Check.NotNullOrWhiteSpace(capacityType, nameof(capacityType));
            Check.Length(capacityType, nameof(capacityType), TerminalCapacityConsts.CapacityTypeMaxLength);
            Check.NotNullOrWhiteSpace(unit, nameof(unit));
            Check.Length(unit, nameof(unit), TerminalCapacityConsts.UnitMaxLength);
            Check.NotNullOrWhiteSpace(measurementMethod, nameof(measurementMethod));
            Check.Length(measurementMethod, nameof(measurementMethod), TerminalCapacityConsts.MeasurementMethodMaxLength);

            var terminalCapacity = await _terminalCapacityRepository.GetAsync(id);

            terminalCapacity.Name = name;
            terminalCapacity.Description = description;
            terminalCapacity.CapacityType = capacityType;
            terminalCapacity.MaxValue = maxValue;
            terminalCapacity.Unit = unit;
            terminalCapacity.MeasurementMethod = measurementMethod;
            terminalCapacity.BenchmarkValue = benchmarkValue;
            terminalCapacity.IsActive = isActive;

            terminalCapacity.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _terminalCapacityRepository.UpdateAsync(terminalCapacity);
        }

    }
}