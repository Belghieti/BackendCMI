using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.MenuLines
{
    public partial interface IMenuLineRepository : IRepository<MenuLine, int>
    {

        Task DeleteAllAsync(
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
            CancellationToken cancellationToken = default);
        Task<List<MenuLine>> GetListAsync(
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
                    CancellationToken cancellationToken = default
                );

        Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default);
    }
}