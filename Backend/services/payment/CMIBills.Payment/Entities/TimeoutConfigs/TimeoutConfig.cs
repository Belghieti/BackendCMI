using CMIBills.Payment.Enums.Actors;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace CMIBills.Payment.Entities.TimeoutConfigs
{
    public class TimeoutConfig : FullAuditedAggregateRoot<Guid>
    {
        public string Code { get; private set; }
        public ActorType? ActorType { get; private set; }
        public Guid? ActorId { get; private set; }
        public bool IsDefault { get; private set; }
        public int SyncTimeoutSeconds { get; private set; }
        public int SyncRetriesNumber { get; private set; }
        public int SyncRetryDelayMs { get; private set; }
        public bool AsyncEnabled { get; private set; }
        public string AsyncStepDelaysJson { get; private set; }
        public int MaxSyncConsultationRetries { get; private set; }
        public bool IsEnabled { get; private set; }

        private TimeoutConfig()
        {
        }

        public TimeoutConfig(
            Guid id,
            string code,
            int syncTimeoutSeconds,
            int syncRetriesNumber,
            int syncRetryDelayMs,
            bool asyncEnabled,
            string asyncStepDelaysJson,
            int maxSyncConsultationRetries,
            bool isEnabled = true,
            ActorType? actorType = null,
            Guid? actorId = null,
            bool isDefault = false
        ) : base(id)
        {
            SetCode(code);
            SetActorType(actorType);
            SetActorId(actorId);
            SetIsDefault(isDefault);
            SetSyncSettings(syncTimeoutSeconds, syncRetriesNumber, syncRetryDelayMs, maxSyncConsultationRetries);
            SetAsyncSettings(asyncEnabled, asyncStepDelaysJson);
            SetIsEnabled(isEnabled);
        }

        public void SetCode(string code)
        {
            Code = Check.NotNullOrWhiteSpace(code, nameof(code), maxLength: 128);
        }

        public void SetActorType(ActorType? actorType)
        {
            ActorType = actorType;
        }

        public void SetActorId(Guid? actorId)
        {
            ActorId = actorId;
        }

        public void SetIsDefault(bool isDefault)
        {
            IsDefault = isDefault;
        }

        public void SetSyncSettings(int syncTimeoutSeconds, int syncRetriesNumber, int syncRetryDelayMs, int maxSyncConsultationRetries)
        {
            Check.Positive(syncTimeoutSeconds, nameof(syncTimeoutSeconds));
            Check.Range(syncRetriesNumber, nameof(syncRetriesNumber), 0, int.MaxValue);
            Check.Range(syncRetryDelayMs, nameof(syncRetryDelayMs), 0, int.MaxValue);
            Check.Range(maxSyncConsultationRetries, nameof(maxSyncConsultationRetries), 0, int.MaxValue);

            SyncTimeoutSeconds = syncTimeoutSeconds;
            SyncRetriesNumber = syncRetriesNumber;
            SyncRetryDelayMs = syncRetryDelayMs;
            MaxSyncConsultationRetries = maxSyncConsultationRetries;
        }

        public void SetAsyncSettings(bool asyncEnabled, string asyncStepDelaysJson)
        {
            AsyncEnabled = asyncEnabled;
            AsyncStepDelaysJson = Check.NotNullOrWhiteSpace(asyncStepDelaysJson, nameof(asyncStepDelaysJson));
        }

        public void SetIsEnabled(bool isEnabled)
        {
            IsEnabled = isEnabled;
        }
    }
}
