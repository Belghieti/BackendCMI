//using Microsoft.AspNetCore.Authorization;
//using Microsoft.OpenApi.Models;
//using Swashbuckle.AspNetCore.SwaggerGen;
//using System.Collections.Generic;
//using System.Linq;

//namespace CMIBills.Authentication.POS.Authorization
//{
//    public class POSAuthOperationFilter : IOperationFilter
//    {
//        public void Apply(OpenApiOperation operation, OperationFilterContext context)
//        {
//            // Check if the action has POS authorization requirements
//            var hasPOSAuth = context.MethodInfo.DeclaringType?.GetCustomAttributes(true)
//                .OfType<AuthorizeAttribute>()
//                .Any(attr => attr.AuthenticationSchemes?.Contains("POSAuth") == true) ?? false;

//            if (!hasPOSAuth)
//            {
//                hasPOSAuth = context.MethodInfo.GetCustomAttributes(true)
//                    .OfType<AuthorizeAttribute>()
//                    .Any(attr => attr.AuthenticationSchemes?.Contains("POSAuth") == true);
//            }

//            // Also check for any custom POS authorization attributes
//            var hasCustomPOSAuth = context.MethodInfo.GetCustomAttributes(true)
//                .Any(attr => attr.GetType().Name.Contains("POS") && attr.GetType().Name.Contains("Authorize"));

//            if (!hasCustomPOSAuth)
//            {
//                hasCustomPOSAuth = context.MethodInfo.DeclaringType?.GetCustomAttributes(true)
//                    .Any(attr => attr.GetType().Name.Contains("POS") && attr.GetType().Name.Contains("Authorize")) ?? false;
//            }

//            if (hasPOSAuth || hasCustomPOSAuth)
//            {
//                operation.Security = new List<OpenApiSecurityRequirement>
//                {
//                    new OpenApiSecurityRequirement
//                    {
//                        {
//                            new OpenApiSecurityScheme
//                            {
//                                Reference = new OpenApiReference
//                                {
//                                    Type = ReferenceType.SecurityScheme,
//                                    Id = "POS-Headers"   // X-Terminal-ID
//                                }
//                            },
//                            new string[] {}
//                        },
//                        {
//                            new OpenApiSecurityScheme
//                            {
//                                Reference = new OpenApiReference
//                                {
//                                    Type = ReferenceType.SecurityScheme,
//                                    Id = "POS-Session"   // X-Session-Token
//                                }
//                            },
//                            new string[] {}
//                        }
//                    }
//                };
//            }
//        }
//    }
//}



// CMIBills.Authentication.POS/Authorization/POSAuthOperationFilter.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using POSAuthClient.Authorization;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Collections.Generic;
using System.Linq;

namespace CMIBills.Authentication.POS.Authorization
{
    public class POSAuthOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            // Check for RequireDualAuth attribute
            var hasDualAuth = context.MethodInfo.GetCustomAttributes(true)
                .OfType<RequireDualAuthAttribute>()
                .Any();

            if (!hasDualAuth)
            {
                hasDualAuth = context.MethodInfo.DeclaringType?.GetCustomAttributes(true)
                    .OfType<RequireDualAuthAttribute>()
                    .Any() ?? false;
            }

            if (hasDualAuth)
            {
                operation.Security = new List<OpenApiSecurityRequirement>
                {
                    new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "Bearer"  // User JWT
                                }
                            },
                            new string[] {}
                        },
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "POS-Headers"   // X-Terminal-ID
                                }
                            },
                            new string[] {}
                        },
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "POS-Session"   // X-Session-Token
                                }
                            },
                            new string[] {}
                        }
                    }
                };
                return;
            }

            // Original POS-only auth check
            var hasPOSAuth = context.MethodInfo.DeclaringType?.GetCustomAttributes(true)
                .OfType<AuthorizeAttribute>()
                .Any(attr => attr.AuthenticationSchemes?.Contains("POSAuth") == true) ?? false;

            if (!hasPOSAuth)
            {
                hasPOSAuth = context.MethodInfo.GetCustomAttributes(true)
                    .OfType<AuthorizeAttribute>()
                    .Any(attr => attr.AuthenticationSchemes?.Contains("POSAuth") == true);
            }

            var hasCustomPOSAuth = context.MethodInfo.GetCustomAttributes(true)
                .Any(attr => attr.GetType().Name.Contains("POS") && attr.GetType().Name.Contains("Authorize"));

            if (!hasCustomPOSAuth)
            {
                hasCustomPOSAuth = context.MethodInfo.DeclaringType?.GetCustomAttributes(true)
                    .Any(attr => attr.GetType().Name.Contains("POS") && attr.GetType().Name.Contains("Authorize")) ?? false;
            }

            if (hasPOSAuth || hasCustomPOSAuth)
            {
                operation.Security = new List<OpenApiSecurityRequirement>
                {
                    new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "POS-Headers"
                                }
                            },
                            new string[] {}
                        },
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "POS-Session"
                                }
                            },
                            new string[] {}
                        }
                    }
                };
            }
        }
    }
}