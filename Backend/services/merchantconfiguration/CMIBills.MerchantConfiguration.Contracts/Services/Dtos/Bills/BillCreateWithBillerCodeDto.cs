using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.Bills
{
    public class BillCreateWithBillerCodeDto
    {

        /// <summary>
        /// Path to the article's picture. Present on the BULK-IMPORT dto on purpose: importing a
        /// shop's catalogue is exactly when the pictures arrive, and without it every imported
        /// article would need a second pass to get one.
        /// </summary>
        public string? LogoPath { get; set; }

        [Required]
        public string BillerCode { get; set; }
        [Required]
        public string Reference { get; set; } = null!;
        [Required]
        public string ExternalReference { get; set; } = null!;
        [Required]
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public string? Category { get; set; }
        public string? Currency { get; set; }
        public string? Priority { get; set; }
        public string? Status { get; set; }
        public string? FtouratiId { get; set; }
        public DateTime SyncDate { get; set; }
        public bool IsActive { get; set; }
        public string? Notes { get; set; }
    }
   
}
