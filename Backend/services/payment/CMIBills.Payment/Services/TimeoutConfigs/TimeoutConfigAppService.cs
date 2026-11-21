using AutoMapper.Internal.Mappers;
using CMIBills.Payment.Data.TimeoutConfigs;
using CMIBills.Payment.Entities.TimeoutConfigs;
using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Permissions;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.ObjectMapping;
using IObjectMapper = Volo.Abp.ObjectMapping.IObjectMapper;

namespace CMIBills.Payment.Services.TimeoutConfigs
{
    [IgnoreAntiforgeryToken]
    public class TimeoutConfigAppService : ApplicationService , ITimeoutConfigAppService
    {
        private readonly TimeoutConfigManager _manager;
        private readonly IObjectMapper _objectMapper;
        private readonly ITimeoutConfigRepository _repository;

        public TimeoutConfigAppService(
            TimeoutConfigManager manager, IObjectMapper objectMapper, ITimeoutConfigRepository repository)
        {
            _manager = manager;
            _objectMapper = objectMapper;
            _repository = repository;
        }

        // F-52: this read is consumed IN-PROCESS by PaymentProcessingService during payment
        // completion. Adding [Authorize] would fire the ABP interceptor mid-payment (no/insufficient
        // user context in the terminal/background path) and silently fall back to appsettings timeouts.
        // Instead remove it from the HTTP auto-API entirely (closes the anonymous read) — the in-process
        // DI call is unaffected by RemoteService(false).
        [RemoteService(false)]
        public async Task<TimeoutConfigDto> GetResolvedAsync(ResolveTimeoutConfigInput input)
        {
            var entity = await _manager.ResolveAsync(input.ActorType, input.ActorId);
            return _objectMapper.Map<TimeoutConfig, TimeoutConfigDto>(entity);
        }

        // F-52: no in-process caller (verified) → safe to gate the HTTP read behind the permission.
        [Authorize(PaymentPermissions.TimeoutConfigs.Default)]
        public async Task<TimeoutConfigDto> GetDefaultAsync()
        {
            var entity = await _manager.GetDefaultAsync();
            return _objectMapper.Map<TimeoutConfig, TimeoutConfigDto>(entity);
        }

        [Authorize(PaymentPermissions.TimeoutConfigs.Create)]
        public async Task<TimeoutConfigDto> CreateAsync(CreateTimeoutConfigDto input)
        {
            await _manager.CheckCodeUniqueAsync(input.Code, null);
            await _manager.CheckDefaultRulesAsync(input.IsDefault);

            var entity = new TimeoutConfig(
                GuidGenerator.Create(),
                input.Code,
                input.SyncTimeoutSeconds,
                input.SyncRetriesNumber,
                input.SyncRetryDelayMs,
                input.AsyncEnabled,
                input.AsyncStepDelaysJson,
                input.MaxSyncConsultationRetries,
                input.IsEnabled,
                input.ActorType,
                input.ActorId,
                input.IsDefault
            );

            await _repository.InsertAsync(entity);
            await _manager.InvalidateAsync(entity.ActorType, entity.ActorId);

            return ObjectMapper.Map<TimeoutConfig, TimeoutConfigDto>(entity);
        }

        /* ---------- UPDATE ---------- */

        [Authorize(PaymentPermissions.TimeoutConfigs.Edit)]
        public async Task<TimeoutConfigDto> UpdateAsync(
            Guid id,
            UpdateTimeoutConfigDto input)
        {
            var entity = await _repository.GetAsync(id);

            var oldActorType = entity.ActorType;
            var oldActorId = entity.ActorId;

            await _manager.CheckCodeUniqueAsync(input.Code, id);

            if (input.IsDefault && !entity.IsDefault)
            {
                await _manager.CheckDefaultRulesAsync(true, id);
            }

            entity.SetCode(input.Code);
            entity.SetActorType(input.ActorType);
            entity.SetActorId(input.ActorId);
            entity.SetIsDefault(input.IsDefault);
            entity.SetSyncSettings(
                input.SyncTimeoutSeconds,
                input.SyncRetriesNumber,
                input.SyncRetryDelayMs,
                input.MaxSyncConsultationRetries);
            entity.SetAsyncSettings(
                input.AsyncEnabled,
                input.AsyncStepDelaysJson);
            entity.SetIsEnabled(input.IsEnabled);

            await _repository.UpdateAsync(entity);

            await _manager.InvalidateAsync(oldActorType, oldActorId);
            await _manager.InvalidateAsync(entity.ActorType, entity.ActorId);

            return ObjectMapper.Map<TimeoutConfig, TimeoutConfigDto>(entity);
        }

        [Authorize(PaymentPermissions.TimeoutConfigs.Delete)]
        public async Task DeleteAsync(Guid id)
        {
            var entity = await _repository.GetAsync(id);
            await _manager.CheckDeleteAsync(entity);
            await _repository.DeleteAsync(id);
            await _manager.InvalidateAsync(entity.ActorType, entity.ActorId);
        }
    }
}