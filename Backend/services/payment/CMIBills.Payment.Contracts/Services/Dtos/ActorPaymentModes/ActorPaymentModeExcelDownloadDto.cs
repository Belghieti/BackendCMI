using CMIBills.Payment.Enums.Actors;
using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.Payment.ActorPaymentModes
{
    public abstract class ActorPaymentModeExcelDownloadDtoBase
    {
        public string DownloadToken { get; set; } = null!;

        public string? FilterText { get; set; }

        public Guid? ActorId { get; set; }
        public int? PaymentModeIdMin { get; set; }
        public int? PaymentModeIdMax { get; set; }
        public bool? IsEnabled { get; set; }
        public ActorType? ActorType { get; set; }
        public Guid? ActorTypeId { get; set; }

        public ActorPaymentModeExcelDownloadDtoBase()
        {

        }
    }
}