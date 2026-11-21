using CMIBills.MerchantConfiguration.Enums;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace CMIBills.MerchantConfiguration.Entities.Views
{
    [Table("vw_terminal_configuration")]
    [Keyless]
    public class TerminalConfigurationView
    {
        public Guid TerminalInternalId { get; set; }
        public string? TerminalExternalId { get; set; }
        public string? TerminalSerialNumber { get; set; }
        public string? TerminalMacAddress { get; set; }
        public string? TerminalModel { get; set; }
        public string? TerminalFirmwareVersion { get; set; }
        public DateTime? TerminalLastConfigUpdate { get; set; }
        public string? TerminalStatus { get; set; }
        public bool TerminalPushModeActive { get; set; }
        public string? MerchantId { get; set; }
        public string? MerchantName { get; set; }
        public Guid? MerchantActorId { get; set; }
        public string? PdvId { get; set; }
        public string? PdvName { get; set; }
        public string? NtfyServerUrl { get; set; }
        public string? NtfyTopic { get; set; }
        public string? PaymentMethodsData { get; set; } 
        public string? CreditorThemeData { get; set; } 
        /// <summary>Null when the PDV does not accept SoftPOS. See <c>PointsOfService.SoftPosMerchantCode</c>.</summary>
        public string? SoftPosMerchantCode { get; set; }
        public ReceiptPrintMode PrintMode { get; set; }
        public string? PrintReceiptTypes { get; set; }
        public bool TerminalExtractiveModeActive { get; set; }
        public bool TerminalDeclarativeModeActive { get; set; }
        public string? PaymentModesData { get; set; }
    }
}
