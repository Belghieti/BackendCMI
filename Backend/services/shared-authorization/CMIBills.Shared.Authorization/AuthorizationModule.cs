using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AutoMapper;
using Volo.Abp.Modularity;
using Volo.Abp.Application;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.Shared.Authorization.Data;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.Shared.Authorization;

[DependsOn(
    typeof(AuthorizationContractsModule),
    typeof(AbpDddApplicationModule),
    typeof(AbpAutoMapperModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpEntityFrameworkCoreModule)
)]
public class AuthorizationModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<IMvcBuilder>(mvcBuilder =>
        {
            mvcBuilder.AddApplicationPartIfNotExists(typeof(AuthorizationModule).Assembly);
        });
    }
    
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddAutoMapperObjectMapper<AuthorizationModule>();
        Configure<AbpAutoMapperOptions>(options =>
        {
            options.AddMaps<AuthorizationModule>(validate: true);
        });
        
        context.Services.AddAbpDbContext<AuthorizationDbContext>(options =>
        {
            options.AddDefaultRepositories<IAuthorizationDbContext>(includeAllEntities: true);
            
            /* Add custom repositories here. Example:
             * options.AddRepository<Question, EfCoreQuestionRepository>();
             */
        });
    }
}
