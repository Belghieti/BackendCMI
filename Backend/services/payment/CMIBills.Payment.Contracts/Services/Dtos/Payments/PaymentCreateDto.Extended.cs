using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;

namespace CMIBills.Payment.Payments
{
    public class PaymentCreateDto : PaymentCreateDtoBase
    {
        //Write your custom code here...
        public List<ImpayeParam> Articles { get; set; } = new();
        public string? Store { get; set; }
        public string? PdvCode { get; set; }
        public string? CashierId { get; set; }
        public string? QrCode { get; set; }
        public string? SerialNumber { get; set; }
        public string? OrderId { get; set; }
        public string? CreancierId { get; set; }
        public string? CreanceId { get; set; }
        public string? RefReglement { get; set; }
        public string? CodeReconciliation { get; set; }
        public bool? IsTotal { get; set; } = true;
    }
}