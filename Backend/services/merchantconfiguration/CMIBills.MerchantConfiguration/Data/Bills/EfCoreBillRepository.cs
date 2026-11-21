using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.MerchantConfiguration.Data;

namespace CMIBills.MerchantConfiguration.Bills
{
    public abstract class EfCoreBillRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, Bill, Guid>
    {
        public EfCoreBillRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<Bill>> GetListAsync(
            string? filterText = null,
            Guid? billerId = null,
            string? reference = null,
            string? externalReference = null,
            string? name = null,
            string? description = null,
            string? category = null,
            string? currency = null,
            string? priority = null,
            string? status = null,
            string? ftouratiId = null,
            DateTime? syncDateMin = null,
            DateTime? syncDateMax = null,
            bool? isActive = null,
            string? notes = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, billerId, reference, externalReference, name, description, category, currency, priority, status, ftouratiId, syncDateMin, syncDateMax, isActive, notes);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? BillConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            Guid? billerId = null,
            string? reference = null,
            string? externalReference = null,
            string? name = null,
            string? description = null,
            string? category = null,
            string? currency = null,
            string? priority = null,
            string? status = null,
            string? ftouratiId = null,
            DateTime? syncDateMin = null,
            DateTime? syncDateMax = null,
            bool? isActive = null,
            string? notes = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, billerId, reference, externalReference, name, description, category, currency, priority, status, ftouratiId, syncDateMin, syncDateMax, isActive, notes);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<Bill> ApplyFilter(
            IQueryable<Bill> query,
            string? filterText = null,
            Guid? billerId = null,
            string? reference = null,
            string? externalReference = null,
            string? name = null,
            string? description = null,
            string? category = null,
            string? currency = null,
            string? priority = null,
            string? status = null,
            string? ftouratiId = null,
            DateTime? syncDateMin = null,
            DateTime? syncDateMax = null,
            bool? isActive = null,
            string? notes = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Reference!.Contains(filterText!) || e.ExternalReference!.Contains(filterText!) || e.Name!.Contains(filterText!) || e.Description!.Contains(filterText!) || e.Category!.Contains(filterText!) || e.Currency!.Contains(filterText!) || e.Priority!.Contains(filterText!) || e.Status!.Contains(filterText!) || e.FtouratiId!.Contains(filterText!) || e.Notes!.Contains(filterText!))
                    .WhereIf(billerId.HasValue, e => e.BillerId == billerId)
                    .WhereIf(!string.IsNullOrWhiteSpace(reference), e => e.Reference.Contains(reference))
                    .WhereIf(!string.IsNullOrWhiteSpace(externalReference), e => e.ExternalReference.Contains(externalReference))
                    .WhereIf(!string.IsNullOrWhiteSpace(name), e => e.Name.Contains(name))
                    .WhereIf(!string.IsNullOrWhiteSpace(description), e => e.Description.Contains(description))
                    .WhereIf(!string.IsNullOrWhiteSpace(category), e => e.Category.Contains(category))
                    .WhereIf(!string.IsNullOrWhiteSpace(currency), e => e.Currency.Contains(currency))
                    .WhereIf(!string.IsNullOrWhiteSpace(priority), e => e.Priority.Contains(priority))
                    .WhereIf(!string.IsNullOrWhiteSpace(status), e => e.Status.Contains(status))
                    .WhereIf(!string.IsNullOrWhiteSpace(ftouratiId), e => e.FtouratiId.Contains(ftouratiId))
                    .WhereIf(syncDateMin.HasValue, e => e.SyncDate >= syncDateMin!.Value)
                    .WhereIf(syncDateMax.HasValue, e => e.SyncDate <= syncDateMax!.Value)
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive)
                    .WhereIf(!string.IsNullOrWhiteSpace(notes), e => e.Notes.Contains(notes));
        }
    }
}