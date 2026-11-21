using Localization.Resources.AbpUi;
using CMIBills.POSAuthentication.Localization;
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

namespace CMIBills.POSAuthentication;

[DependsOn(
    typeof(AbpValidationModule),
    typeof(AbpUiModule),
    typeof(AbpAuthorizationAbstractionsModule),
    typeof(VoloAbpCommercialSuiteTemplatesModule),
    typeof(AbpDddApplicationContractsModule),
    typeof(AbpDddDomainSharedModule)
    )]
public class CMIBillsPOSAuthenticationContractsModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpVirtualFileSystemOptions>(options =>
        {
            options.FileSets.AddEmbedded<CMIBillsPOSAuthenticationContractsModule>();
        });

        Configure<AbpLocalizationOptions>(options =>
        {
            options.Resources
                .Add<POSAuthenticationResource>("en")
                .AddBaseTypes(typeof(AbpValidationResource), typeof(AbpUiResource))
                .AddVirtualJson("/Localization/POSAuthentication");
        });

        Configure<AbpExceptionLocalizationOptions>(options =>
        {
            // "POSAuth", NOT "POSAuthentication" — and the one token is the whole difference.
            //
            // ABP localizes a BusinessException by taking the segment of the error code BEFORE the
            // FIRST COLON and looking it up here. Every code this service declares is prefixed
            // "POSAuth:" (TerminalHostingErrorCodes, SoftPosLoginErrorCodes), so the segment is
            // "POSAuth". Registering the service's full name meant the mapping never matched, and
            // with SendExceptionsDetailsToClients=false (F-19) every one of those ~30 codes had its
            // message replaced by "An internal error occurred during your request!" — a whole service
            // silently un-localized by a single token.
            //
            // Fixed HERE rather than by renaming the codes: the codes are the wire contract, pinned
            // verbatim by the Epic 3 characterization tests precisely so they cannot drift, whereas
            // this string is internal and matching it costs nothing.
            options.MapCodeNamespace("POSAuth", typeof(POSAuthenticationResource));
        });
    }
}
