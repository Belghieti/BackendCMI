using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.Services.QrCode
{
    [RemoteService(false)]
    public class QrCodeAppService : QrCodeAppServiceBase , IQrCodeAppService
    {
        public QrCodeAppService(ICryptographyAppService cryptographyAppService) : base(cryptographyAppService) { }
    }
}
