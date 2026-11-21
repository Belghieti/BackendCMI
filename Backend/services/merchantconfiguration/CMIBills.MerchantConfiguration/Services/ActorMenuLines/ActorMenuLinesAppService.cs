using CMIBills.MerchantConfiguration.ActorMenuLines;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.MerchantConfiguration.Services.Authorization;
using CMIBills.MerchantConfiguration.TpeConfiguration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Linq.Dynamic.Core;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.ActorMenuLines
{
    /// <summary>
    /// CRUD for the per-actor menu-line visibility overrides (sparse ActorMenuLine table).
    /// Every write invalidates the LOCAL caches this feature owns via <see cref="TerminalConfigCacheInvalidator"/>.
    /// </summary>
    // API endpoints consumed by token-auth clients (backoffice SPA / tooling). ABP already skips
    // anti-forgery for Bearer-authenticated calls; [IgnoreAntiforgeryToken] also lets cookie-auth
    // callers through without a CSRF token, so these writes never 400 on a stray session cookie.
    [Authorize(MerchantConfigurationPermissions.ActorMenuLines.Default)]
    [IgnoreAntiforgeryToken]
    public class ActorMenuLinesAppService : ApplicationService, IActorMenuLinesAppService
    {
        private readonly IActorMenuLineRepository _actorMenuLineRepository;
        private readonly ActorMenuLineManager _actorMenuLineManager;
        private readonly TerminalConfigCacheInvalidator _cacheInvalidator;

        public ActorMenuLinesAppService(
            IActorMenuLineRepository actorMenuLineRepository,
            ActorMenuLineManager actorMenuLineManager,
            TerminalConfigCacheInvalidator cacheInvalidator)
        {
            _actorMenuLineRepository = actorMenuLineRepository;
            _actorMenuLineManager = actorMenuLineManager;
            _cacheInvalidator = cacheInvalidator;
        }

        // W3 list-scoping ④ resolver. Property injection keeps the generated constructor untouched, matching the
        // convention used by PointsOfServicesAppService / OperatorsAppService.
        private IAccessibleActorScopeResolver ScopeResolver
            => LazyServiceProvider.LazyGetRequiredService<IAccessibleActorScopeResolver>();

        /// <summary>
        /// GET actor-menu-lines. Scopes the list to the caller's accessible actor subtree. This app-service is a
        /// single (non-partial) class, so the scoping is applied INLINE (no base override). Unrestricted callers
        /// (super-admin / cmiuser) get the unscoped query (actorScope = null); an empty scope returns an empty page
        /// WITHOUT touching the database; otherwise the scope is pushed down as ActorId ∈ set in the repository.
        /// The terminal menu-resolution path (ActorMenuLineVisibilityResolver / TpeMenuComposer) uses
        /// IActorMenuLineRepository directly and never calls this method, so it is unaffected (HTTP-caller-only).
        /// </summary>
        public virtual async Task<PagedResultDto<ActorMenuLineDto>> GetListAsync(GetActorMenuLinesInput input)
        {
            var scope = await ScopeResolver.ResolveForCurrentCallerAsync();

            if (scope.IsEmpty)
            {
                return new PagedResultDto<ActorMenuLineDto>(0, new List<ActorMenuLineDto>());
            }

            // null ⇒ unrestricted (no id filter); otherwise the concrete accessible actor-id set.
            IReadOnlyCollection<Guid>? actorScope = scope.IsUnrestricted ? null : scope.ActorIds;

            var totalCount = await _actorMenuLineRepository.GetCountAsync(
                actorScope, input.FilterText, input.ActorId, input.MenuLineId, input.IsEnabled, input.ActorType, input.ActorTypeId);
            var items = await _actorMenuLineRepository.GetListAsync(
                actorScope, input.FilterText, input.ActorId, input.MenuLineId, input.IsEnabled, input.ActorType, input.ActorTypeId,
                input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<ActorMenuLineDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<ActorMenuLine>, List<ActorMenuLineDto>>(items)
            };
        }

        /// <summary>
        /// GET actor-menu-lines/{id}. Attribute-only actor scoping via the HTTP action filter (override row → its
        /// ActorId). The class-level [Authorize(ActorMenuLines.Default)] still applies. RequireActorAccess is
        /// HTTP-only, so any in-process caller of GetAsync would be unaffected.
        /// </summary>
        [RequireActorAccess(EntityKind = ActorEntityKind.ActorMenuLine)]
        public virtual async Task<ActorMenuLineDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<ActorMenuLine, ActorMenuLineDto>(await _actorMenuLineRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.ActorMenuLines.Delete)]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(EntityKind = ActorEntityKind.ActorMenuLine)]
        public virtual async Task DeleteAsync(Guid id)
        {
            var actorMenuLine = await _actorMenuLineRepository.FindAsync(id);
            await _actorMenuLineRepository.DeleteAsync(id);

            if (actorMenuLine != null)
            {
                await _cacheInvalidator.InvalidateByActorAsync(actorMenuLine.ActorId);
            }
        }

        [Authorize(MerchantConfigurationPermissions.ActorMenuLines.Create)]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(ActorIdArgument = "input", ActorIdProperty = "ActorId")]
        public virtual async Task<ActorMenuLineDto> CreateAsync(ActorMenuLineCreateDto input)
        {
            var actorMenuLine = await _actorMenuLineManager.CreateAsync(
                input.ActorId, input.MenuLineId, input.IsEnabled, input.ActorType, input.ActorTypeId);

            await _cacheInvalidator.InvalidateByActorAsync(actorMenuLine.ActorId);

            return ObjectMapper.Map<ActorMenuLine, ActorMenuLineDto>(actorMenuLine);
        }

        [Authorize(MerchantConfigurationPermissions.ActorMenuLines.Edit)]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(EntityKind = ActorEntityKind.ActorMenuLine)]
        public virtual async Task<ActorMenuLineDto> UpdateAsync(Guid id, ActorMenuLineUpdateDto input)
        {
            // Capture the previous actor so a re-pointed override invalidates BOTH old and new actors.
            var previous = await _actorMenuLineRepository.FindAsync(id);
            var previousActorId = previous?.ActorId;

            var actorMenuLine = await _actorMenuLineManager.UpdateAsync(
                id, input.ActorId, input.MenuLineId, input.IsEnabled, input.ActorType, input.ActorTypeId, input.ConcurrencyStamp);

            if (previousActorId.HasValue && previousActorId.Value != actorMenuLine.ActorId)
            {
                await _cacheInvalidator.InvalidateByActorAsync(previousActorId.Value);
            }

            await _cacheInvalidator.InvalidateByActorAsync(actorMenuLine.ActorId);

            return ObjectMapper.Map<ActorMenuLine, ActorMenuLineDto>(actorMenuLine);
        }
    }
}
