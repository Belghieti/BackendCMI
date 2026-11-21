using CMIBills.Payment.Enums.Payments;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class GetPaymentHistoryInput : PagedAndSortedResultRequestDto
    {
        // Optional filters
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public PaymentStatus? Status { get; set; }
        public string? PaymentMethod { get; set; }

        public string? FatouratiTransactionNumber { get; set; }
        public decimal? MinAmount { get; set; }
        public decimal? MaxAmount { get; set; }

        public GetPaymentHistoryInput()
        {
            MaxResultCount = 20;
            Sorting = "CreationTime desc"; 
        }
    }
}
