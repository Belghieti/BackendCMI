using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.BulkOperation
{
    public class BulkOperationResult<T>
    {
        public int TotalRequested { get; set; }
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public List<OperationResultItem<T>> Items { get; set; } = new List<OperationResultItem<T>>();

        // Summary
        public string GetSummary() =>
            $"Total: {TotalRequested} | Success: {SuccessCount} | Failed: {FailureCount}";
    }
}
