using System;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.Domain.Services;

namespace CMIBills.MerchantConfiguration.FatouratiSystemKeys
{
    public abstract class FatouratiSystemKeyManagerBase : DomainService
    {
        protected IFatouratiSystemKeyRepository _fatouratiSystemKeyRepository;

        public FatouratiSystemKeyManagerBase(IFatouratiSystemKeyRepository fatouratiSystemKeyRepository)
        {
            _fatouratiSystemKeyRepository = fatouratiSystemKeyRepository;
        }

        public virtual async Task<FatouratiSystemKey> CreateAsync(
            string aquereurID,
            string typeCanal,
            string modeID,
            string encryptedSecretKey,
            bool isActive,
            string? label = null)
        {
            Check.NotNullOrWhiteSpace(aquereurID, nameof(aquereurID));
            Check.Length(aquereurID, nameof(aquereurID), FatouratiSystemKeyConsts.AquereurIDMaxLength);
            Check.NotNullOrWhiteSpace(typeCanal, nameof(typeCanal));
            Check.Length(typeCanal, nameof(typeCanal), FatouratiSystemKeyConsts.TypeCanalMaxLength);
            Check.NotNullOrWhiteSpace(modeID, nameof(modeID));
            Check.Length(modeID, nameof(modeID), FatouratiSystemKeyConsts.ModeIDMaxLength);
            Check.NotNullOrWhiteSpace(encryptedSecretKey, nameof(encryptedSecretKey));

            var existing = await _fatouratiSystemKeyRepository.FindByTripletAsync(aquereurID, typeCanal, modeID);
            if (existing != null)
            {
                throw new BusinessException("FATOURATI_SYSTEM_KEY_ALREADY_EXISTS")
                    .WithData("AquereurID", aquereurID)
                    .WithData("TypeCanal", typeCanal)
                    .WithData("ModeID", modeID);
            }

            var entity = new FatouratiSystemKey(
                GuidGenerator.Create(),
                aquereurID,
                typeCanal,
                modeID,
                encryptedSecretKey,
                isActive,
                label);

            return await _fatouratiSystemKeyRepository.InsertAsync(entity);
        }

        public virtual async Task<FatouratiSystemKey> UpdateAsync(
            Guid id,
            string aquereurID,
            string typeCanal,
            string modeID,
            string encryptedSecretKey,
            bool isActive,
            string? label = null,
            [CanBeNull] string? concurrencyStamp = null)
        {
            Check.NotNullOrWhiteSpace(aquereurID, nameof(aquereurID));
            Check.NotNullOrWhiteSpace(typeCanal, nameof(typeCanal));
            Check.NotNullOrWhiteSpace(modeID, nameof(modeID));
            Check.NotNullOrWhiteSpace(encryptedSecretKey, nameof(encryptedSecretKey));

            var entity = await _fatouratiSystemKeyRepository.GetAsync(id);

            if (entity.AquereurID != aquereurID || entity.TypeCanal != typeCanal || entity.ModeID != modeID)
            {
                var conflict = await _fatouratiSystemKeyRepository.FindByTripletAsync(aquereurID, typeCanal, modeID);
                if (conflict != null && conflict.Id != id)
                {
                    throw new BusinessException("FATOURATI_SYSTEM_KEY_ALREADY_EXISTS")
                        .WithData("AquereurID", aquereurID)
                        .WithData("TypeCanal", typeCanal)
                        .WithData("ModeID", modeID);
                }
            }

            entity.AquereurID = aquereurID;
            entity.TypeCanal = typeCanal;
            entity.ModeID = modeID;
            entity.EncryptedSecretKey = encryptedSecretKey;
            entity.IsActive = isActive;
            entity.Label = label;

            entity.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _fatouratiSystemKeyRepository.UpdateAsync(entity);
        }
    }
}
