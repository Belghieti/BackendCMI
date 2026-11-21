using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.BillGroups
{
    public partial interface IBillGroupRepository : IRepository<BillGroup, int>
    {

        Task DeleteAllAsync(
            string? filterText = null,
            string? code = null,
            Guid? billId = null,
            string? billCode = null,
            string? billerCode = null,
            string? name = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default);
        Task<List<BillGroup>> GetListAsync(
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
                    CancellationToken cancellationToken = default
                );

        Task<long> GetCountAsync(
            string? filterText = null,
            string? code = null,
            Guid? billId = null,
            string? billCode = null,
            string? billerCode = null,
            string? name = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default);
    }
}