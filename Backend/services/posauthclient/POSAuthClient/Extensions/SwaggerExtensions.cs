using CMIBills.Authentication.POS.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace POSAuthClient.Extensions
{
    public static class SwaggerExtensions
    {
        public static IServiceCollection AddPOSAuthSwagger(this IServiceCollection services,
            Action<SwaggerGenOptions> configure = null)
        {
            services.Configure<SwaggerGenOptions>(options =>
            {
                // Add POS authentication security scheme
                options.AddSecurityDefinition("POS-Headers", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.ApiKey,
                    In = ParameterLocation.Header,
                    Name = "X-Terminal-ID",
                    Description = "POS Authentication Headers",
                    Scheme = "POS-Headers"
                });

                // Add the operation filter
                options.OperationFilter<POSAuthOperationFilter>();

                configure?.Invoke(options);
            });

            return services;
        }
    }
}
