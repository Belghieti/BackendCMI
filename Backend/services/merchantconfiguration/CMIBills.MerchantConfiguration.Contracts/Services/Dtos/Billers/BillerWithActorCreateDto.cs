using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.Billers
{
    public class BillerWithActorCreateDto
    {
        // Actor properties
        public string Name { get; set; }
        public string Code { get; set; }
        public string Description { get; set; }
        public bool IsActive { get; set; }

        // Biller-specific properties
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
    }

}
