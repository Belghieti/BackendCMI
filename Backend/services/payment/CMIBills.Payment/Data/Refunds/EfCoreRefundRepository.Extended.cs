using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.Payment.Data;

namespace CMIBills.Payment.Refunds
{
    public class EfCoreRefundRepository : EfCoreRefundRepositoryBase, IRefundRepository
    {
        public EfCoreRefundRepository(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public async Task<Refund> FindByPaymentRefAsync(
            string paymentRef,
            CancellationToken cancellationToken = default)
        {
            return await (await GetDbSetAsync())
                .FirstOrDefaultAsync(r => r.PaymentRef == paymentRef,
                    cancellationToken);
        }

        public async Task<Refund> FindByFatouratiTransactionRefAsync(
            string fatouratiTransactionRef,
            CancellationToken cancellationToken = default)
        {
            return await (await GetDbSetAsync())
                .FirstOrDefaultAsync(r => r.FatouratiTransactionRef == fatouratiTransactionRef,
                    cancellationToken);
        }

    }
}