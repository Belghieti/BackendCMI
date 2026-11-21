using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Data;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class PaymentHistoryDto : EntityDto<Guid>
    {
        public string Reference { get; set; }
        public string ExternalRef { get; set; }
        public decimal TotalAmount { get; set; }
        public string Currency { get; set; }

        [JsonConverter(typeof(JsonStringEnumConverter))]
        public PaymentStatus? PaymentStatus { get; set; }
        public string PaymentMethod { get; set; }
        public string PaymentMode { get; set; }
        public string PaymentChannel { get; set; }
        public string FailureReason { get; set; }
        public string TransactionRef { get; set; }
        public string TerminalRef { get; set; }
        public Guid? TerminalId { get; set; }
        public string Store { get; set; }
        public string PdvCode { get; set; }
        public string CashierId { get; set; }
        public string OrderId { get; set; }
        public string CreancierId { get; set; }
        public string CreanceId { get; set; }
        public string RefReglement { get; set; }
        public string CodeReconciliation { get; set; }
        public bool? IsTotal { get; set; }
        public DateTime CreationTime { get; set; }
        public DateTime? LastModificationTime { get; set; }
        public string? QrCode { get; set; }
        public string? RefTxSysPmt { get; set; }
        // Simplified articles list for history view
        public List<ImpayeParam> Articles { get; set; } = new();
        public ExtraPropertyDictionary ExtraProperties { get; set; } = new();
    }
}
