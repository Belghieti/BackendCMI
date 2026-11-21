using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace CMIBills.Creances.Bills
{
    public abstract class BillManagerBase : DomainService
    {
        protected IBillRepository _billRepository;

        public BillManagerBase(IBillRepository billRepository)
        {
            _billRepository = billRepository;
        }

        public virtual async Task<Bill> CreateAsync(
        Guid billerId, string reference, string externalReference, string name, string description, string category, string currency, string priority, string status, string ftouratiId, DateTime syncDate, bool isActive, string notes)
        {
            Check.NotNullOrWhiteSpace(reference, nameof(reference));
            Check.Length(reference, nameof(reference), BillConsts.ReferenceMaxLength);
            Check.NotNullOrWhiteSpace(externalReference, nameof(externalReference));
            Check.Length(externalReference, nameof(externalReference), BillConsts.ExternalReferenceMaxLength);
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), BillConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));
            Check.NotNullOrWhiteSpace(category, nameof(category));
            Check.Length(category, nameof(category), BillConsts.CategoryMaxLength);
            Check.NotNullOrWhiteSpace(currency, nameof(currency));
            Check.Length(currency, nameof(currency), BillConsts.CurrencyMaxLength);
            Check.NotNullOrWhiteSpace(priority, nameof(priority));
            Check.Length(priority, nameof(priority), BillConsts.PriorityMaxLength);
            Check.NotNullOrWhiteSpace(status, nameof(status));
            Check.Length(status, nameof(status), BillConsts.StatusMaxLength);
            Check.NotNullOrWhiteSpace(ftouratiId, nameof(ftouratiId));
            Check.Length(ftouratiId, nameof(ftouratiId), BillConsts.FtouratiIdMaxLength);
            Check.NotNull(syncDate, nameof(syncDate));
            Check.NotNullOrWhiteSpace(notes, nameof(notes));

            var bill = new Bill(
             GuidGenerator.Create(),
             billerId, reference, externalReference, name, description, category, currency, priority, status, ftouratiId, syncDate, isActive, notes
             );

            return await _billRepository.InsertAsync(bill);
        }

        public virtual async Task<Bill> UpdateAsync(
            Guid id,
            Guid billerId, string reference, string externalReference, string name, string description, string category, string currency, string priority, string status, string ftouratiId, DateTime syncDate, bool isActive, string notes
        )
        {
            Check.NotNullOrWhiteSpace(reference, nameof(reference));
            Check.Length(reference, nameof(reference), BillConsts.ReferenceMaxLength);
            Check.NotNullOrWhiteSpace(externalReference, nameof(externalReference));
            Check.Length(externalReference, nameof(externalReference), BillConsts.ExternalReferenceMaxLength);
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.Length(name, nameof(name), BillConsts.NameMaxLength);
            Check.NotNullOrWhiteSpace(description, nameof(description));
            Check.NotNullOrWhiteSpace(category, nameof(category));
            Check.Length(category, nameof(category), BillConsts.CategoryMaxLength);
            Check.NotNullOrWhiteSpace(currency, nameof(currency));
            Check.Length(currency, nameof(currency), BillConsts.CurrencyMaxLength);
            Check.NotNullOrWhiteSpace(priority, nameof(priority));
            Check.Length(priority, nameof(priority), BillConsts.PriorityMaxLength);
            Check.NotNullOrWhiteSpace(status, nameof(status));
            Check.Length(status, nameof(status), BillConsts.StatusMaxLength);
            Check.NotNullOrWhiteSpace(ftouratiId, nameof(ftouratiId));
            Check.Length(ftouratiId, nameof(ftouratiId), BillConsts.FtouratiIdMaxLength);
            Check.NotNull(syncDate, nameof(syncDate));
            Check.NotNullOrWhiteSpace(notes, nameof(notes));

            var bill = await _billRepository.GetAsync(id);

            bill.BillerId = billerId;
            bill.Reference = reference;
            bill.ExternalReference = externalReference;
            bill.Name = name;
            bill.Description = description;
            bill.Category = category;
            bill.Currency = currency;
            bill.Priority = priority;
            bill.Status = status;
            bill.FtouratiId = ftouratiId;
            bill.SyncDate = syncDate;
            bill.IsActive = isActive;
            bill.Notes = notes;

            return await _billRepository.UpdateAsync(bill);
        }

    }
}