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

namespace CMIBills.MerchantConfiguration.MenuLines
{
    public abstract class EfCoreMenuLineRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, MenuLine, int>
    {
        public EfCoreMenuLineRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task DeleteAllAsync(
            string? filterText = null,
                        string? name = null,
            string? code = null,
            string? displayName = null,
            string? icon = null,
            int? orderMin = null,
            int? orderMax = null,
            string? route = null,
            string? permissionName = null,
            bool? isActive = null,
            bool? isGroup = null,
            int? parentIdMin = null,
            int? parentIdMax = null,
            CancellationToken cancellationToken = default)
        {

            var query = await GetQueryableAsync();

            query = ApplyFilter(query, filterText, name, code, displayName, icon, orderMin, orderMax, route, permissionName, isActive, isGroup, parentIdMin, parentIdMax);

            var ids = query.Select(x => x.Id);
            await DeleteManyAsync(ids, cancellationToken: GetCancellationToken(cancellationToken));
        }

        public virtual async Task<List<MenuLine>> GetListAsync(
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? displayName = null,
            string? icon = null,
            int? orderMin = null,
            int? orderMax = null,
            string? route = null,
            string? permissionName = null,
            bool? isActive = null,
            bool? isGroup = null,
            int? parentIdMin = null,
            int? parentIdMax = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, name, code, displayName, icon, orderMin, orderMax, route, permissionName, isActive, isGroup, parentIdMin, parentIdMax);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? MenuLineConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? displayName = null,
            string? icon = null,
            int? orderMin = null,
            int? orderMax = null,
            string? route = null,
            string? permissionName = null,
            bool? isActive = null,
            bool? isGroup = null,
            int? parentIdMin = null,
            int? parentIdMax = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, name, code, displayName, icon, orderMin, orderMax, route, permissionName, isActive, isGroup, parentIdMin, parentIdMax);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<MenuLine> ApplyFilter(
            IQueryable<MenuLine> query,
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? displayName = null,
            string? icon = null,
            int? orderMin = null,
            int? orderMax = null,
            string? route = null,
            string? permissionName = null,
            bool? isActive = null,
            bool? isGroup = null,
            int? parentIdMin = null,
            int? parentIdMax = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Name!.Contains(filterText!) || e.Code!.Contains(filterText!) || e.DisplayName!.Contains(filterText!) || e.Icon!.Contains(filterText!) || e.Route!.Contains(filterText!) || e.PermissionName!.Contains(filterText!))
                    .WhereIf(!string.IsNullOrWhiteSpace(name), e => e.Name.Contains(name))
                    .WhereIf(!string.IsNullOrWhiteSpace(code), e => e.Code.Contains(code))
                    .WhereIf(!string.IsNullOrWhiteSpace(displayName), e => e.DisplayName.Contains(displayName))
                    .WhereIf(!string.IsNullOrWhiteSpace(icon), e => e.Icon.Contains(icon))
                    .WhereIf(orderMin.HasValue, e => e.Order >= orderMin!.Value)
                    .WhereIf(orderMax.HasValue, e => e.Order <= orderMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(route), e => e.Route.Contains(route))
                    .WhereIf(!string.IsNullOrWhiteSpace(permissionName), e => e.PermissionName.Contains(permissionName))
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive)
                    .WhereIf(isGroup.HasValue, e => e.IsGroup == isGroup)
                    .WhereIf(parentIdMin.HasValue, e => e.ParentId >= parentIdMin!.Value)
                    .WhereIf(parentIdMax.HasValue, e => e.ParentId <= parentIdMax!.Value);
        }
    }
}