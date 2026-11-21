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

namespace CMIBills.Payment.PaymentModes
{
    public class EfCorePaymentModeRepository : EfCorePaymentModeRepositoryBase, IPaymentModeRepository
    {
        public EfCorePaymentModeRepository(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public async Task<PaymentMode?> FindByCodeAsync(string code, CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .FirstOrDefaultAsync(x => x.Code == code);
        }
    }
}