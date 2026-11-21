using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.Billers
{
    public class BillerCompleteInfo
    {
        /// <summary>EXTRACTIVE (a creditor) or DECLARATIVE (a merchant). Blank/null = unclassified.</summary>
        public string BillerType { get; set; }

        /// <summary>Path to the biller's logo. A path, not the image.</summary>
        public string LogoPath { get; set; }

        // Biller Information
        public Guid BillerId { get; set; }
        public Guid? TenantId { get; set; }
        public string BusinessType { get; set; }
        public string VatNumber { get; set; }
        public string BankAccountNumber { get; set; }
        public string BankName { get; set; }
        public string Iban { get; set; }
        public string Swift { get; set; }
        public decimal CreditLimit { get; set; }
        public int PaymentTerms { get; set; }
        public DateTime ContractStartDate { get; set; }
        public DateTime ContractEndDate { get; set; }
        public decimal CommissionRate { get; set; }
        public string RiskLevel { get; set; }
        public string KycStatus { get; set; }
        public string FatouratiId { get; set; }
        public Guid? ParentActorId { get; set; }

        public bool IsCancelable { get; set; }
        public bool IsConfirmable { get; set; }
        public bool IsRefundable { get; set; }
        public bool IsReversible { get; set; }
        public bool IsDeletable { get; set; }
        public bool IsAutoConfirmed { get; set; }

        // Actor Information
        public Guid ActorId { get; set; }
        public string ActorName { get; set; }
        public string ActorCode { get; set; }
        public string ActorDescription { get; set; }
        public bool ActorIsActive { get; set; }

        // Actor Type Information  
        public Guid ActorTypeId { get; set; }
        public string ActorTypeCode { get; set; }
        public string ActorTypeLabel { get; set; }
        public string ActorTypeDescription { get; set; }
        public bool ActorTypeIsActive { get; set; }
    }
}
