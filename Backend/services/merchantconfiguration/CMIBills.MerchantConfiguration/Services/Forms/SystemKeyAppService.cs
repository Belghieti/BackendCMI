using CMIBills.MerchantConfiguration.Consts;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.MerchantConfiguration.Services.Dtos.Forms;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.Services.Forms
{
    // F-57: de-exposed. The anonymous system-key catalogue is used only by the in-process MC gRPC
    // handler (GetAllSystemKeys); DI resolution is unaffected by [RemoteService(false)].
    [RemoteService(false)]
    public class SystemKeyAppService : ApplicationService, ISystemKeyAppService
    {
        public List<SystemKeyDto> GetAll()
        {
            return SystemKeys.All
                .Select(k => new SystemKeyDto
                {
                    Key = k,
                    DisplayName = GetDisplayName(k)
                })
                .ToList();
        }

        private string GetDisplayName(string key)
        {
            return key switch
            {
                SystemKeys.ClientName => "Client Name",
                SystemKeys.ClientPhone => "Client Phone",
                SystemKeys.ClientEmail => "Client Email",
                SystemKeys.ArticleId => "Article ID",
                SystemKeys.ArticleName => "Article Name",
                SystemKeys.ArticleDescription => "Article Description",
                SystemKeys.ArticleAmount => "Article Amount",
                SystemKeys.ArticleDueDate => "Article Due Date",
                SystemKeys.GeneralCountryCode => "Country Code",
                SystemKeys.GeneralCurrency => "Currency",
                _ => key
            };
        }
    }
}
