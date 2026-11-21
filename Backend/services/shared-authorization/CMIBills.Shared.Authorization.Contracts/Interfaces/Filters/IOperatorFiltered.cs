using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Shared.Authorization.Interfaces.Filters
{
    public interface IOperatorFiltered : IActorFiltered
    {
        Guid ParentAcortId { get; }
    }
}
