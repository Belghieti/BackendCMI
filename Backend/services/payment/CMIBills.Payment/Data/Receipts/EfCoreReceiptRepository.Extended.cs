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

namespace CMIBills.Payment.Receipts
{
    public class EfCoreReceiptRepository : EfCoreReceiptRepositoryBase, IReceiptRepository
    {
        public EfCoreReceiptRepository(IDbContextProvider<PaymentDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }
    }
}