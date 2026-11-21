using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.TerminalStatuses
{
    public abstract class TerminalStatusManagerBase : DomainService
    {
        protected ITerminalStatusRepository _terminalStatusRepository;

        public TerminalStatusManagerBase(ITerminalStatusRepository terminalStatusRepository)
        {
            _terminalStatusRepository = terminalStatusRepository;
        }

        public virtual async Task<TerminalStatus> CreateAsync(
        string code, string label, string description, bool isActive)
        {
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.Length(code, nameof(code), TerminalStatusConsts.CodeMaxLength);
            Check.NotNullOrWhiteSpace(label, nameof(label));
            Check.Length(label, nameof(label), TerminalStatusConsts.LabelMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));

            var terminalStatus = new TerminalStatus(
             GuidGenerator.Create(),
             code, label, description, isActive
             );

            return await _terminalStatusRepository.InsertAsync(terminalStatus);
        }

        public virtual async Task<TerminalStatus> UpdateAsync(
            Guid id,
            string code, string label, string description, bool isActive, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(code, nameof(code));
            Check.Length(code, nameof(code), TerminalStatusConsts.CodeMaxLength);
            Check.NotNullOrWhiteSpace(label, nameof(label));
            Check.Length(label, nameof(label), TerminalStatusConsts.LabelMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));

            var terminalStatus = await _terminalStatusRepository.GetAsync(id);

            terminalStatus.Code = code;
            terminalStatus.Label = label;
            terminalStatus.Description = description;
            terminalStatus.IsActive = isActive;

            terminalStatus.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _terminalStatusRepository.UpdateAsync(terminalStatus);
        }

    }
}