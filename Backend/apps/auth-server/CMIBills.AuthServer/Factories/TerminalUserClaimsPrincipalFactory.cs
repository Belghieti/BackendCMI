using CMIBills.AuthServer.Grpc.InBound.Services;
using CMIBills.AuthServer.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;

namespace CMIBills.AuthServer.Factories
{
    [Dependency(ReplaceServices = true)]
    [ExposeServices(typeof(AbpUserClaimsPrincipalFactory))]
    public class TerminalUserClaimsPrincipalFactory : AbpUserClaimsPrincipalFactory
    {
        private readonly MerchantConfigurationService _merchantConfigurationService;
        private readonly IClientTypeContext _clientTypeContext;
        private readonly ILogger<TerminalUserClaimsPrincipalFactory> _logger;

        public TerminalUserClaimsPrincipalFactory(
            UserManager<Volo.Abp.Identity.IdentityUser> userManager,
            RoleManager<Volo.Abp.Identity.IdentityRole> roleManager,
            IOptions<IdentityOptions> options,
            ICurrentPrincipalAccessor currentPrincipalAccessor,
            IAbpClaimsPrincipalFactory abpClaimsPrincipalFactory,
            MerchantConfigurationService merchantConfigurationService,
            IClientTypeContext clientTypeContext,
            ILogger<TerminalUserClaimsPrincipalFactory> logger)
            : base(userManager, roleManager, options, currentPrincipalAccessor, abpClaimsPrincipalFactory)
        {
            _merchantConfigurationService = merchantConfigurationService;
            _clientTypeContext = clientTypeContext;
            _logger = logger;
        }

        [UnitOfWork]
        public override async Task<ClaimsPrincipal> CreateAsync(Volo.Abp.Identity.IdentityUser user)
        {
            var principal = await base.CreateAsync(user);
            var identity = principal.Identities.First();

            // 🔹 NEW: Add clientType claim from context (set by SoftPosLoginAppService or TerminalLoginAppService)
            var clientType = _clientTypeContext?.CurrentClientType ?? "ClassicPOS";
            AddClaim(identity, "clientType", clientType);
            _logger.LogInformation(
                "=== FACTORY === Added clientType claim for User {UserId}: ClientType='{ClientType}' (Context Instance: {ContextId}, IsNull: {IsNull})",
                user.Id, clientType, _clientTypeContext?.GetHashCode() ?? 0, _clientTypeContext == null);

            try
            {
                // Fetch the Access Tree (False = Active only)
                var accessTree = await _merchantConfigurationService.GetUserAccessTreeAsync(user.Id, includeInactive: false);

                if (accessTree != null)
                {
                    // Helper to convert any IEnumerable<string> to comma-separated string
                    string ToCsv(IEnumerable<string> list)
                        => string.Join(",", list.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct());

                    //Add Operators
                    var operatorsCsv = ToCsv(accessTree.OperatorIds);
                    if (!string.IsNullOrWhiteSpace(operatorsCsv))
                        AddClaim(identity, "user_operators", operatorsCsv);
                    
                    var operatorCodesCsv = ToCsv(accessTree.OperatorCodes);
                    if (!string.IsNullOrWhiteSpace(operatorCodesCsv))
                        AddClaim(identity, "user_operator_codes", operatorCodesCsv);
                    
                    //Add PDVs 
                    var pdvsCsv = ToCsv(accessTree.PdvIds);
                    if (!string.IsNullOrWhiteSpace(pdvsCsv))
                        AddClaim(identity, "user_pdvs", pdvsCsv);

                    var pdvsCodesCsv = ToCsv(accessTree.PdvCodes);
                    if (!string.IsNullOrWhiteSpace(pdvsCodesCsv))
                        AddClaim(identity, "user_pdv_codes", pdvsCodesCsv);

                    //Add Terminals 
                    var terminalsCsv = ToCsv(accessTree.TerminalIds);
                    if (!string.IsNullOrWhiteSpace(terminalsCsv))
                        AddClaim(identity, "user_terminals", terminalsCsv);

                    var terminalCodesCsv = ToCsv(accessTree.TerminalCodes);
                    if (!string.IsNullOrWhiteSpace(terminalCodesCsv))
                        AddClaim(identity, "user_terminal_codes", terminalCodesCsv);
                    
                    //Add Assigned Actor Type
                    AddClaim(identity, "assigned_actor_type", accessTree.AssignedActorType.ToString());

                    //Add Token TTL claims
                    AddClaim(identity, "access_token_ttl_minutes", accessTree.AccessTokenTtlMinutes.ToString());
                    AddClaim(identity, "refresh_token_ttl_minutes", accessTree.RefreshTokenTtlMinutes.ToString());

                    _logger.LogInformation(
                        "Added Claims for User {UserId}: Operators={OpCount}, PDVs={PdvCount}, Terminals={TermCount}, AssignedActorType={ActorType}, AccessTTL={AccessTtl}min, RefreshTTL={RefreshTtl}min",
                        user.Id, accessTree.OperatorIds.Count, accessTree.PdvIds.Count, accessTree.TerminalIds.Count,
                        accessTree.AssignedActorType, accessTree.AccessTokenTtlMinutes, accessTree.RefreshTokenTtlMinutes);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to fetch Access Tree for User {UserId} during claim generation.", user.Id);
            }

            return principal;
        }

        private void AddClaim(ClaimsIdentity identity, string type, string value)
        {
            identity.AddClaim(new Claim(type, value));
        }
    }
}