using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.Payment.PaymentModes
{
    public partial interface IPaymentModeRepository : IRepository<PaymentMode, int>
    {
        Task<List<PaymentMode>> GetListAsync(
            string? filterText = null,
            string? code = null,
            string? name = null,
            string? description = null,
            bool? isActive = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default
        );

        Task<long> GetCountAsync(
            string? filterText = null,
            string? code = null,
            string? name = null,
            string? description = null,
            bool? isActive = null,
            CancellationToken cancellationToken = default);
    }
}