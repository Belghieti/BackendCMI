using CMIBills.Payment.Services.Dtos.QrCode;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.Services.QrCode
{
    public partial interface IQrCodeAppService : IApplicationService
    {
        Task<QrCodeResponse> GenerateFatouratiQrCodeAsync(QrCodeFatouratiRequest input);
    }
}
