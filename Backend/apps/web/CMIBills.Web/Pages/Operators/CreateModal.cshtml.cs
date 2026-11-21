using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.OperatorTypes;
using CMIBills.MerchantConfiguration.Services.Dtos.Operators;
using CMIBills.MerchantConfiguration.Shared;
using CMIBills.MerchantConfiguration.TerminalBrands;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using static CMIBills.MerchantConfiguration.Permissions.MerchantConfigurationPermissions;
namespace CMIBills.MerchantConfiguration.Web.Pages.Operators
{
    public abstract class CreateModalModelBase : AbpPageModel
    {

        [BindProperty]
        public OperatorCreateViewModel Operator { get; set; }
        public List<SelectListItem> OperatorTypes { get; set; }
        public List<SelectListItem> Actor { get; set; }

        protected IOperatorsAppService _operatorsAppService;
        protected IOperatorTypesAppService _operatorTypesAppService;
        protected IActorsAppService _actorsAppService;

        public CreateModalModelBase(
        IOperatorsAppService operatorsAppService,
        IOperatorTypesAppService operatorTypesAppService,
        IActorsAppService actorsAppService)
        {
            _operatorsAppService = operatorsAppService;
            _operatorTypesAppService = operatorTypesAppService;
            _actorsAppService = actorsAppService;

            Operator = new();
            OperatorTypes = new();
            Actor = new();
        }

        public virtual async Task OnGetAsync()
        {
            Operator = new OperatorCreateViewModel();
            
            var actorsResult = await _actorsAppService.GetListAsync(new GetActorsInput());

            Actor = BuildSelectList(
                (await _actorsAppService.GetListAsync(new GetActorsInput())).Items,
                t => t.Name,
                t => t.Id.ToString()
            );

            OperatorTypes = BuildSelectList(
                (await _operatorTypesAppService.GetListAsync(new GetOperatorTypesInput())).Items,
                t => t.Label,
                t => t.Id.ToString()
            );
        }

        public virtual async Task<IActionResult> OnPostAsync()
        {

            await _operatorsAppService.CreateWithActorAsync(ObjectMapper.Map<OperatorCreateViewModel, OperatorWithActorCreateDto>(Operator));
            return NoContent();
        }

        protected List<SelectListItem> BuildSelectList<T>(IEnumerable<T> items, Func<T, string> textSelector, Func<T, string> valueSelector)
        {
            var list = new List<SelectListItem>
            {
                new SelectListItem { Text = "Choisir...", Value = "", Selected = true }
            };
            list.AddRange(items.Select(item => new SelectListItem
            {
                Text = textSelector(item),
                Value = valueSelector(item)
            }));
            return list;
        }
    }


    public class OperatorCreateViewModel : OperatorWithActorCreateDto
    {
    }
}