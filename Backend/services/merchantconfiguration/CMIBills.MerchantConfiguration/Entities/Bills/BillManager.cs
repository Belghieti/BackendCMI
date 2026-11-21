using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.Bills
{
    public abstract class BillManagerBase : DomainService
    {
        protected IBillRepository _billRepository;

        public BillManagerBase(IBillRepository billRepository)
        {
            _billRepository = billRepository;
        }

        public virtual async Task<Bill> CreateAsync(
        Guid billerId, string reference, string externalReference, string name, DateTime syncDate, bool isActive, string? description = null, string? category = null, string? currency = null, string? priority = null, string? status = null, string? ftouratiId = null, string? notes = null)
        {
            Check.NotNullOrWhiteSpace(reference, nameof(reference));
            Check.NotNullOrWhiteSpace(externalReference, nameof(externalReference));
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.NotNull(syncDate, nameof(syncDate));

            var bill = new Bill(
             GuidGenerator.Create(),
             billerId, reference, externalReference, name, syncDate, isActive, description, category, currency, priority, status, ftouratiId, notes
             );

            return await _billRepository.InsertAsync(bill);
        }

        public virtual async Task<Bill> UpdateAsync(
            Guid id,
            Guid billerId, string reference, string externalReference, string name, DateTime syncDate, bool isActive, string? description = null, string? category = null, string? currency = null, string? priority = null, string? status = null, string? ftouratiId = null, string? notes = null, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(reference, nameof(reference));
            Check.NotNullOrWhiteSpace(externalReference, nameof(externalReference));
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.NotNull(syncDate, nameof(syncDate));

            var bill = await _billRepository.GetAsync(id);

            bill.BillerId = billerId;
            bill.Reference = reference;
            bill.ExternalReference = externalReference;
            bill.Name = name;
            bill.SyncDate = syncDate;
            bill.IsActive = isActive;
            bill.Description = description;
            bill.Category = category;
            bill.Currency = currency;
            bill.Priority = priority;
            bill.Status = status;
            bill.FtouratiId = ftouratiId;
            bill.Notes = notes;

            bill.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _billRepository.UpdateAsync(bill);
        }

    }
}