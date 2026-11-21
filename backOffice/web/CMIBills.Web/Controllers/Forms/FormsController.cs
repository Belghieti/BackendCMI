using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.MerchantConfiguration.Web.Controllers.Forms;

[Route("[controller]/[action]")]
public class FormsController : AbpController
{
    [HttpGet]
    public virtual async Task<PartialViewResult> ChildDataGrid(Guid formId)
    {
        return PartialView("~/Pages/Shared/Forms/_ChildDataGrids.cshtml", formId);
    }
}