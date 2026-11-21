using CMIBills.MerchantConfiguration.Services.Dtos.Forms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.Services.Forms
{
    public interface ISystemKeyAppService : IApplicationService
    {
        List<SystemKeyDto> GetAll();
    }
}
