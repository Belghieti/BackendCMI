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

namespace CMIBills.MerchantConfiguration.BillGroups
{
    public abstract class EfCoreBillGroupRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, BillGroup, int>
    {
        public EfCoreBillGroupRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task DeleteAllAsync(
            string? filterText = null,
                        string? code = null,
            Guid? billId = null,
            string? billCode = null,
            string? billerCode = null,
            string? name = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default)
        {

            var query = await GetQueryableAsync();

            query = ApplyFilter(query, filterText, code, billId, billCode, billerCode, name, isActive);

            var ids = query.Select(x => x.Id);
            await DeleteManyAsync(ids, cancellationToken: GetCancellationToken(cancellationToken));
        }

        public virtual async Task<List<BillGroup>> GetListAsync(
            string? filterText = null,
            string? code = null,
            Guid? billId = null,
            string? billCode = null,
            string? billerCode = null,
            string? name = null,
            bool? isActive = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, code, billId, billCode, billerCode, name, isActive);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? BillGroupConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            string? code = null,
            Guid? billId = null,
            string? billCode = null,
            string? billerCode = null,
            string? name = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, code, billId, billCode, billerCode, name, isActive);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<BillGroup> ApplyFilter(
            IQueryable<BillGroup> query,
            string? filterText = null,
            string? code = null,
            Guid? billId = null,
            string? billCode = null,
            string? billerCode = null,
            string? name = null,
            bool? isActive = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Code!.Contains(filterText!) || e.BillCode!.Contains(filterText!) || e.BillerCode!.Contains(filterText!) || e.Name!.Contains(filterText!))
                    .WhereIf(!string.IsNullOrWhiteSpace(code), e => e.Code.Contains(code))
                    .WhereIf(billId.HasValue, e => e.BillId == billId)
                    .WhereIf(!string.IsNullOrWhiteSpace(billCode), e => e.BillCode.Contains(billCode))
                    .WhereIf(!string.IsNullOrWhiteSpace(billerCode), e => e.BillerCode.Contains(billerCode))
                    .WhereIf(!string.IsNullOrWhiteSpace(name), e => e.Name.Contains(name))
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive);
        }
    }
}