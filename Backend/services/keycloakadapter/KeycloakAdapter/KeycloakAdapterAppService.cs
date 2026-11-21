using KeycloakAdapter.Localization;
using Volo.Abp.Application.Services;

namespace KeycloakAdapter;

public abstract class KeycloakAdapterAppService : ApplicationService
{
    protected KeycloakAdapterAppService()
    {
        LocalizationResource = typeof(KeycloakAdapterResource);
        ObjectMapperContext = typeof(KeycloakAdapterModule);
    }
}
