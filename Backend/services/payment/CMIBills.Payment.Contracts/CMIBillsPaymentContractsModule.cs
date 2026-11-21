using Localization.Resources.AbpUi;
using CMIBills.Payment.Localization;
using Volo.Abp.Commercial.SuiteTemplates;
using Volo.Abp.Application;
using Volo.Abp.Authorization;
using Volo.Abp.Domain;
using Volo.Abp.Localization;
using Volo.Abp.Localization.ExceptionHandling;
using Volo.Abp.Modularity;
using Volo.Abp.UI;
using Volo.Abp.Validation;
using Volo.Abp.Validation.Localization;
using Volo.Abp.VirtualFileSystem;

namespace CMIBills.Payment;

[DependsOn(
    typeof(AbpValidationModule),
    typeof(AbpUiModule),
    typeof(AbpAuthorizationAbstractionsModule),
    typeof(VoloAbpCommercialSuiteTemplatesModule),
    typeof(AbpDddApplicationContractsModule),
    typeof(AbpDddDomainSharedModule)
    )]
public class CMIBillsPaymentContractsModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<CMIBillsPaymentContractsModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            if (!options.Resources.ContainsKey(typeof(PaymentResource).FullName!))
            {
                options.Resources
                    .Add<PaymentResource>("en")
                    .AddBaseTypes(typeof(AbpValidationResource), typeof(AbpUiResource))
                    .AddVirtualJson("/Localization/Payment");
            }
        });

        Configure<AbpExceptionLocalizationOptions>(options =>
        {
            options.MapCodeNamespace("Payments", typeof(PaymentResource));
        });
    }
}
