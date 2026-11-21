using System;
using Volo.Abp.Timing;

namespace CMIBills.Payment.Helpers
{
    /// <summary>
    /// Time normalization for everything CMI sends us or reads back from us.
    /// </summary>
    /// <remarks>
    /// <para><b>Chosen frame: UTC, stored as <see cref="DateTimeKind.Unspecified"/>.</b></para>
    /// <para>
    /// Every timestamp column in this service is "timestamp without time zone", which carries no
    /// offset - so the frame is a convention we have to pick and hold. We pick UTC because the
    /// published contract states UTC, and we store it Kind=Unspecified because that is the only
    /// Kind a "timestamp without time zone" column accepts under Npgsql's strict mode.
    /// </para>
    /// <para>
    /// Note the service currently runs with Npgsql legacy timestamp behaviour ON - the
    /// [ModuleInitializer] in PaymentDbContextFactory sets the switch, and module initializers run
    /// at assembly load in the web host too, not only at design time. Under legacy mode Npgsql
    /// ignores Kind and writes whatever wall-clock it is handed, which is precisely why
    /// normalizing here matters: without it a "10:00Z" from CMI would be stored verbatim as 10:00
    /// next to a Clock.Now value stored as 11:00 local, silently mixing two frames in one column.
    /// Normalizing also keeps us correct if that fragile switch ever goes away.
    /// </para>
    /// </remarks>
    public static class NotificationTimeHelper
    {
        /// <summary>
        /// "Now" in the storage frame. Clock.Now is Kind=Local today (no AbpClockOptions is
        /// configured, so ABP's Clock returns DateTime.Now); ToUniversalTime converts it, and is a
        /// no-op should AbpClockOptions ever be switched to Utc - so this stays correct either way.
        /// </summary>
        public static DateTime NowUtc(IClock clock)
        {
            return DateTime.SpecifyKind(clock.Now.ToUniversalTime(), DateTimeKind.Unspecified);
        }

        /// <summary>
        /// Normalizes an inbound instant to the storage frame. Robust for all three Kinds, so it
        /// cannot throw whatever CMI sends:
        /// Utc -> kept verbatim; Local -> converted; Unspecified -> taken to already be UTC
        /// (a naive timestamp on this contract means UTC).
        /// </summary>
        public static DateTime ToStorageUtc(DateTime value)
        {
            return value.Kind switch
            {
                DateTimeKind.Utc => DateTime.SpecifyKind(value, DateTimeKind.Unspecified),
                DateTimeKind.Local => DateTime.SpecifyKind(value.ToUniversalTime(), DateTimeKind.Unspecified),
                _ => value
            };
        }

        public static DateTime? ToStorageUtc(DateTime? value)
        {
            return value.HasValue ? ToStorageUtc(value.Value) : null;
        }

        /// <summary>
        /// Normalizes an inbound calendar date (businessDate).
        /// </summary>
        /// <remarks>
        /// Deliberately NOT time-zone converted. A business date is a calendar day, not an instant:
        /// converting "2026-07-15T00:00:00Z" to local time on a negative-offset server would land on
        /// 2026-07-14 and silently file the remise under the wrong day. The day CMI wrote is the day
        /// we keep.
        /// </remarks>
        public static DateTime? ToStorageDate(DateTime? value)
        {
            return value.HasValue
                ? DateTime.SpecifyKind(value.Value.Date, DateTimeKind.Unspecified)
                : null;
        }

        /// <summary>
        /// Re-marks a value coming back from a "timestamp without time zone" column (always
        /// Kind=Unspecified) as UTC, so System.Text.Json emits it with the "Z" suffix the published
        /// contract requires.
        /// </summary>
        public static DateTime ToWireUtc(DateTime value)
        {
            return DateTime.SpecifyKind(value, DateTimeKind.Utc);
        }

        public static DateTime? ToWireUtc(DateTime? value)
        {
            return value.HasValue ? ToWireUtc(value.Value) : null;
        }
    }
}
