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

namespace CMIBills.MerchantConfiguration.Forms
{
    public class EfCoreFormRepository : EfCoreFormRepositoryBase, IFormRepository
    {
        public EfCoreFormRepository(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        /// <summary>
        /// Gets an active form by bill ID with its form lines included
        /// </summary>
        public async Task<Form> GetFormByBillIdAsync(Guid billId, CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .Include(f => f.FormLines)
                .Where(f => f.BillId == billId && f.IsActive)
                .OrderByDescending(f => f.Version)
                .FirstOrDefaultAsync(cancellationToken);
        }

        /// <summary>
        /// Gets all forms (active and inactive) by bill ID with their form lines included
        /// </summary>
        public async Task<List<Form>> GetFormsByBillIdAsync(Guid billId, CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .Include(f => f.FormLines)
                .Where(f => f.BillId == billId)
                .OrderByDescending(f => f.Version)
                .ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Checks if a form exists for a specific bill
        /// </summary>
        public async Task<bool> HasFormForBillAsync(Guid billId, CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .AnyAsync(f => f.BillId == billId && f.IsActive, cancellationToken);
        }
    }
}