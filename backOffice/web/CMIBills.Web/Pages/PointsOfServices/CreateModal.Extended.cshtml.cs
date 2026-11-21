using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.MerchantConfiguration.Shared;
using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Volo.Abp.Application.Dtos;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.PdvTypes;
using CMIBills.Payment.PaymentMethods;

namespace CMIBills.MerchantConfiguration.Web.Pages.PointsOfServices
{
    public class CreateModalModel : CreateModalModelBase
    {
        public CreateModalModel(IPointsOfServicesAppService pointsOfServicesAppService,
            IActorsAppService actorsAppService,
            IPdvTypesAppService pdvTypesAppService,
            IPaymentMethodsAppService paymentMethodsAppService)
            : base(pointsOfServicesAppService, actorsAppService, pdvTypesAppService, paymentMethodsAppService)
        {
        }
    }
}