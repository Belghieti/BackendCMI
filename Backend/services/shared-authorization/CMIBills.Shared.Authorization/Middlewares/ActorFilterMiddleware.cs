using CMIBills.Shared.Authorization.Dtos;
using CMIBills.Shared.Authorization.Interfaces.ActorContexts;
using CMIBills.Shared.Authorization.Interfaces.Filters;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Shared.Authorization.Middlewares
{
    public class ActorFilterMiddleware : IMiddleware, ITransientDependency
    {
        private readonly IActorContextService _actorContextService;
        private readonly ActorFilter _actorFilter;
        private readonly ILogger<ActorFilterMiddleware> _logger;

        public ActorFilterMiddleware(
            IActorContextService actorContextService,
            ActorFilter actorFilter, // Inject the scoped data container
            ILogger<ActorFilterMiddleware> logger)
        {
            _actorContextService = actorContextService;
            _actorFilter = actorFilter;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, RequestDelegate next)
        {
            if (context.User?.Identity?.IsAuthenticated == true)
            {
                try
                {
                    // Get actor context from JWT claims
                    var actorContext = _actorContextService.GetCurrentActorContext();

                    _actorFilter.OperatorIds = actorContext.OperatorIds ?? new List<Guid>();
                    _actorFilter.PdvIds = actorContext.PdvIds ?? new List<Guid>();
                    _actorFilter.TerminalIds = actorContext.TerminalIds ?? new List<Guid>();
                    _actorFilter.OperatorCodes = actorContext.OperatorCodes ?? new List<string>();
                    _actorFilter.PdvCodes = actorContext.PdvCodes ?? new List<string>();
                    _actorFilter.TerminalCodes = actorContext.TerminalCodes ?? new List<string>();
                    _actorFilter.AssignedActorType = actorContext.AssignedActorType; 
                    _actorFilter.IsSuperAdmin = actorContext.IsSuperAdmin;
                    _actorFilter.IsEnabled = true;

                    if (_logger.IsEnabled(LogLevel.Debug))
                    {
                        _logger.LogDebug(
                            "Actor filter applied: Type={ActorType}, Operators=[{OperatorIds}], PDVs=[{PdvIds}], Terminals=[{TerminalIds}]",
                            actorContext.AssignedActorType,
                            string.Join(", ", _actorFilter.OperatorIds),
                            string.Join(", ", _actorFilter.PdvIds),
                            string.Join(", ", _actorFilter.TerminalIds)
                        );
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error applying actor filter");
                }
            }

            await next(context);
        }
    }
}
