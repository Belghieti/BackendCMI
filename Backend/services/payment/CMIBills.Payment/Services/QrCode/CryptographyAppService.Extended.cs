using Microsoft.Extensions.Configuration;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.Services.QrCode
{
    [RemoteService(false)]
    public class CryptographyAppService : CryptographyAppServiceBase , ICryptographyAppService
    {
        public CryptographyAppService(IConfiguration configuration) : base(configuration) { }
    }
}
