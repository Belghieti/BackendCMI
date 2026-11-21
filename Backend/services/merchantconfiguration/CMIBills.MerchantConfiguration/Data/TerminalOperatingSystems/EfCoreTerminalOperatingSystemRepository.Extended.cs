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

namespace CMIBills.MerchantConfiguration.TerminalOperatingSystems
{
    public class EfCoreTerminalOperatingSystemRepository : EfCoreTerminalOperatingSystemRepositoryBase, ITerminalOperatingSystemRepository
    {
        public EfCoreTerminalOperatingSystemRepository(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }
    }
}