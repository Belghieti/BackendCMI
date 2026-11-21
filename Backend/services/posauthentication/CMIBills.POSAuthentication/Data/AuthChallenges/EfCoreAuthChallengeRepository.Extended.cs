using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.POSAuthentication.Data;

namespace CMIBills.POSAuthentication.AuthChallenges
{
    public class EfCoreAuthChallengeRepository : EfCoreAuthChallengeRepositoryBase, IAuthChallengeRepository
    {
        public EfCoreAuthChallengeRepository(IDbContextProvider<POSAuthenticationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }
    }
}