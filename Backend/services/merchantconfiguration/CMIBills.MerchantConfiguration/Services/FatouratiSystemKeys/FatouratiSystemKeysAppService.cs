using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Data;
using Volo.Abp.EventBus.Distributed;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.Shared.Etos.MerchantConfigs;
using CMIBills.Shared.Fatourati;

namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    [Authorize(MerchantConfigurationPermissions.FatouratiSystemKeys.Default)]
    [IgnoreAntiforgeryToken]
    public abstract class FatouratiSystemKeysAppServiceBase : ApplicationService
    {
        protected IFatouratiSystemKeyRepository _fatouratiSystemKeyRepository;
        protected FatouratiSystemKeyManager _fatouratiSystemKeyManager;
        protected IFatouratiKeyProtector _keyProtector;
        protected IDistributedEventBus _distributedEventBus;

        public FatouratiSystemKeysAppServiceBase(
            IFatouratiSystemKeyRepository fatouratiSystemKeyRepository,
            FatouratiSystemKeyManager fatouratiSystemKeyManager,
            IFatouratiKeyProtector keyProtector,
            IDistributedEventBus distributedEventBus)
        {
            _fatouratiSystemKeyRepository = fatouratiSystemKeyRepository;
            _fatouratiSystemKeyManager = fatouratiSystemKeyManager;
            _keyProtector = keyProtector;
            _distributedEventBus = distributedEventBus;
        }

        public virtual async Task<PagedResultDto<FatouratiSystemKeyDto>> GetListAsync(GetFatouratiSystemKeysInput input)
        {
            var totalCount = await _fatouratiSystemKeyRepository.GetCountAsync(
                input.FilterText, input.AquereurID, input.TypeCanal, input.ModeID, input.IsActive);

            var items = await _fatouratiSystemKeyRepository.GetListAsync(
                input.FilterText, input.AquereurID, input.TypeCanal, input.ModeID, input.IsActive,
                input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<FatouratiSystemKeyDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<FatouratiSystemKey>, List<FatouratiSystemKeyDto>>(items)
            };
        }

        public virtual async Task<FatouratiSystemKeyDto> GetAsync(Guid id)
        {
            var entity = await _fatouratiSystemKeyRepository.GetAsync(id);
            return ObjectMapper.Map<FatouratiSystemKey, FatouratiSystemKeyDto>(entity);
        }

        [Authorize(MerchantConfigurationPermissions.FatouratiSystemKeys.Create)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<FatouratiSystemKeyDto> CreateAsync(FatouratiSystemKeyCreateDto input)
        {
            if (string.IsNullOrWhiteSpace(input.SecretKey))
            {
                throw new BusinessException("FATOURATI_SYSTEM_KEY_SECRET_REQUIRED");
            }

            var encrypted = _keyProtector.Protect(input.SecretKey);

            var entity = await _fatouratiSystemKeyManager.CreateAsync(
                input.AquereurID,
                input.TypeCanal,
                input.ModeID,
                encrypted,
                input.IsActive,
                input.Label);

            await _distributedEventBus.PublishAsync(new FatouratiSecretKeyChangedEvent
            {
                Id = entity.Id,
                AquereurID = entity.AquereurID,
                TypeCanal = entity.TypeCanal,
                ModeID = entity.ModeID,
                ChangeType = FatouratiSecretKeyChangeType.Created
            });

            return ObjectMapper.Map<FatouratiSystemKey, FatouratiSystemKeyDto>(entity);
        }

        [Authorize(MerchantConfigurationPermissions.FatouratiSystemKeys.Edit)]
        [IgnoreAntiforgeryToken]
        public virtual async Task<FatouratiSystemKeyDto> UpdateAsync(Guid id, FatouratiSystemKeyUpdateDto input)
        {
            // Determine encrypted blob: if a new plain secret was provided, encrypt it; otherwise preserve existing.
            string encrypted;
            if (!string.IsNullOrWhiteSpace(input.SecretKey))
            {
                encrypted = _keyProtector.Protect(input.SecretKey);
            }
            else
            {
                var existing = await _fatouratiSystemKeyRepository.GetAsync(id);
                encrypted = existing.EncryptedSecretKey;
            }

            var entity = await _fatouratiSystemKeyManager.UpdateAsync(
                id,
                input.AquereurID,
                input.TypeCanal,
                input.ModeID,
                encrypted,
                input.IsActive,
                input.Label,
                input.ConcurrencyStamp);

            await _distributedEventBus.PublishAsync(new FatouratiSecretKeyChangedEvent
            {
                Id = entity.Id,
                AquereurID = entity.AquereurID,
                TypeCanal = entity.TypeCanal,
                ModeID = entity.ModeID,
                ChangeType = FatouratiSecretKeyChangeType.Updated
            });

            return ObjectMapper.Map<FatouratiSystemKey, FatouratiSystemKeyDto>(entity);
        }

        [Authorize(MerchantConfigurationPermissions.FatouratiSystemKeys.Delete)]
        [IgnoreAntiforgeryToken]
        public virtual async Task DeleteAsync(Guid id)
        {
            var entity = await _fatouratiSystemKeyRepository.GetAsync(id);

            await _fatouratiSystemKeyRepository.DeleteAsync(id);

            await _distributedEventBus.PublishAsync(new FatouratiSecretKeyChangedEvent
            {
                Id = entity.Id,
                AquereurID = entity.AquereurID,
                TypeCanal = entity.TypeCanal,
                ModeID = entity.ModeID,
                ChangeType = FatouratiSecretKeyChangeType.Deleted
            });
        }
    }
}
