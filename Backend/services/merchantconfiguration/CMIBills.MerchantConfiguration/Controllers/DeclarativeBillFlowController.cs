using CMIBills.Authentication.POS.Authorization;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.Forms;
using CMIBills.MerchantConfiguration.MenuLines;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.MerchantConfiguration.Services.Authorization;
using CMIBills.MerchantConfiguration.Services.Dtos.Billers;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;
using Microsoft.AspNetCore.Mvc;
using POSAuthClient.Authorization;
using Volo.Abp.Application.Dtos;
using Volo.Abp.AspNetCore.Mvc;

namespace CMIBills.MerchantConfiguration.Controllers
{
    [Route("api/merchantconfiguration/declarative")]
    [IgnoreAntiforgeryToken]
    public class DeclarativeBillFlowController : AbpControllerBase
    {
        private readonly IBillsAppService _billsAppService;
        private readonly IBillersAppService _billersAppService;
        private readonly IFormsAppService _formsAppService;
        private readonly IConditionalAuthEnforcer _conditionalAuthEnforcer;

        public DeclarativeBillFlowController(
            IBillsAppService billsAppService,
            IBillersAppService billersAppService,
            IFormsAppService formsAppService,
            IConditionalAuthEnforcer conditionalAuthEnforcer)
        {
            _billsAppService = billsAppService;
            _billersAppService = billersAppService;
            _formsAppService = formsAppService;
            _conditionalAuthEnforcer = conditionalAuthEnforcer;
        }


        /// <summary>
        /// Returns paginated billers (merchant aggregator) with their bills (store aggregator) for a given actor (PDV / TERMINAL /).
        /// </summary>
        [HttpGet("billers-with-bills/{entityType}/{entityId}")]
        [ConditionalPaymentAuth(MerchantConfigurationPermissions.Billers.Default)]
        // MULTI-MERCHANT (E8/S8.3). The box authenticates and names one of its merchants in the route, so
        // the gate has to reach one step below the caller's own chain. WithinChain would refuse exactly
        // the legitimate multi-merchant request while changing nothing for an attacker; every other
        // endpoint keeps WithinChain.
        [RequireActorAccess(ActorIdArgument = "entityId", TerminalRule = TerminalCallerRule.WithinChainOrHosted)]
        public async Task<PagedResultDto<BillerWithActorAndWithBillsDto>> GetBillersWithBillsByActorAsync(
            [FromRoute] string entityType,
            [FromRoute] Guid entityId,
            [FromQuery] PagedAndSortedResultRequestDto input)
        {
            // Data-driven (PDV × DECLARATIVE) auth enforcement — terminal baseline + conditional user.
            await _conditionalAuthEnforcer.EnsureSatisfiedAsync(MenuLinePaymentModeCodes.Declarative);
            return await _billersAppService.GetBillersWithBillsByActorAsync(entityId, entityType, input);
        }


        /// <summary>
        /// Returns the active form for a specific bill.
        /// </summary>
        [HttpGet("forms/bills/{billId}")]
        // F-17 (sweep row 10). Its sibling above carries the gate and this did not, so a terminal could
        // read the declarative form of any bill by id, regardless of its own bill group.
        //
        // WithinCatalogue, not the default SelfOnly. EntityKind.Bill resolves to the BILLER's actor, and
        // SelfOnly then asks whether that equals the caller terminal — which is false for every terminal
        // and every bill, because a biller hangs off an operator through the OPERATOR_BILLER relation and
        // is never in a terminal's chain. Between 2026-09-11 and this change the endpoint answered 403 to
        // every terminal, including for the bills its own catalogue had just returned. WithinChain would
        // not have helped for the same reason; the question a form read has to ask is entitlement, and
        // WithinCatalogue asks it of the catalogue walk itself. EntityKind stays for the BACKOFFICE branch
        // below it, which is scoped on the biller's actor and is correct as it is.
        [RequireActorAccess(EntityKind = ActorEntityKind.Bill, EntityIdArgument = "billId",
                            TerminalRule = TerminalCallerRule.WithinCatalogue)]
        [ConditionalPaymentAuth(MerchantConfigurationPermissions.Forms.Default)]
        public async Task<FormDto> GetFormByBillIdAsync([FromRoute] Guid billId)
        {
            // Data-driven (PDV × DECLARATIVE) auth enforcement — terminal baseline + conditional user.
            await _conditionalAuthEnforcer.EnsureSatisfiedAsync(MenuLinePaymentModeCodes.Declarative);
            return await _formsAppService.GetFormByBillIdAsync(billId);
        }
    }
}
