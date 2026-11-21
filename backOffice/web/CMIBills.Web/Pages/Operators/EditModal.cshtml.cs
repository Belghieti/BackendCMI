using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.OperatorTypes;
using CMIBills.MerchantConfiguration.Services.Dtos.Operators;
using CMIBills.MerchantConfiguration.Shared;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace CMIBills.MerchantConfiguration.Web.Pages.Operators
{
    public abstract class EditModalModelBase : AbpPageModel
    {
        [HiddenInput]
        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty]
        public OperatorUpdateViewModel Operator { get; set; }
        public List<SelectListItem> OperatorTypes { get; set; }
        public List<SelectListItem> Actors { get; set; }
        public List<SelectListItem> ParentName { get; set; }


        protected IOperatorsAppService _operatorsAppService;
        protected IOperatorTypesAppService _operatorTypesAppService;
        protected IActorsAppService _actorsAppService;

        public EditModalModelBase(IOperatorsAppService operatorsAppService,
            IOperatorTypesAppService operatorTypesAppService,
            IActorsAppService actorsAppService)
        {
            _operatorsAppService = operatorsAppService;
            _operatorTypesAppService = operatorTypesAppService;
            _actorsAppService = actorsAppService;

            Operator = new();
            OperatorTypes = new();
            Actors = new();
            ParentName = new();
        }

        public virtual async Task OnGetAsync()
        {
            var operatore = await _operatorsAppService.GetWithActorAsync(Id);
            Operator = ObjectMapper.Map<OperatorWithActorDto, OperatorUpdateViewModel>(operatore);

            // Remplir la liste d�roulante Actors
            var actor = await _actorsAppService.GetListAsync(new GetActorsInput());
            Actors = actor.Items
                .Select(t => new SelectListItem(t.Name, t.Id.ToString(), t.Id == Operator.Actor?.Id))
                .ToList();

            // Remplir la liste d�roulante OperatorTypes
            var types = await _operatorTypesAppService.GetListAsync(new GetOperatorTypesInput());
            OperatorTypes = types.Items
                .Select(t => new SelectListItem(t.Label, t.Id.ToString(), t.Id == Operator.OperatorTypeId))
                .ToList();

            var parent = await _actorsAppService.GetListAsync(new GetActorsInput());
            ParentName = new List<SelectListItem>
            {
                new SelectListItem("Choisir...", "", Operator.ParentCompanyId == null || Operator.ParentCompanyId == Guid.Empty)
            };
            ParentName.AddRange(parent.Items.Select(t => new SelectListItem(t.Name, t.Id.ToString(), t.Id == Operator.ParentCompanyId)));
        }


        public virtual async Task<NoContentResult> OnPostAsync()
        {

            await _operatorsAppService.UpdateWithActorAsync(Id, ObjectMapper.Map<OperatorUpdateViewModel, OperatorWithActorUpdateDto>(Operator));
            return NoContent();
        }
    }

    public class OperatorUpdateViewModel : OperatorWithActorUpdateDto
    {
        public new string MerchantCode { get; set; } = null!;
        public Guid? ActorId { get; set; }
        public ActorDto Actor { get; set; }
    }
}