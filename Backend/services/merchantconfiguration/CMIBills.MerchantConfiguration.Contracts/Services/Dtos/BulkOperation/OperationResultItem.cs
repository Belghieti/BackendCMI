using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.BulkOperation
{
    public class OperationResultItem<T>
    {
        public int RowNumber { get; set; }
        public string Identifier { get; set; } // Reference, Code, etc.
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public T Data { get; set; }
        public Guid? EntityId { get; set; }
    }
}
