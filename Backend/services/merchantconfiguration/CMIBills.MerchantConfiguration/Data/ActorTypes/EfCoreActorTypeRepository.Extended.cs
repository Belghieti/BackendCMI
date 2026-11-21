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

namespace CMIBills.MerchantConfiguration.ActorTypes
{
    public class EfCoreActorTypeRepository : EfCoreActorTypeRepositoryBase, IActorTypeRepository
    {
        public EfCoreActorTypeRepository(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public virtual async Task<ActorType> GetByCodeAsync(string code)
        {
            var dbSet = await GetDbSetAsync();
            return await AsyncExecuter.FirstOrDefaultAsync(
                dbSet.Where(x => x.Code == code)
            );
        }
    }
}