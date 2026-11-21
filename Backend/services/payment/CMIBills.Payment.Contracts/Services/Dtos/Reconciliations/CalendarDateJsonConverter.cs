using System;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace CMIBills.Payment.Services.Dtos.Reconciliations
{
    /// <summary>
    /// Reads a business date as the calendar day it was WRITTEN, whatever offset it carries.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A business date is a calendar day, not an instant. Default DateTime binding converts an
    /// offset-bearing value to the server's local time, which can move the day:
    /// "2026-07-16T00:30:00+02:00" is 2026-07-15T22:30Z and binds to 2026-07-15 on a UTC+1 server -
    /// the remise would be filed under the wrong day.
    /// </para>
    /// <para>
    /// This has to be fixed here, at binding. Normalizing later cannot help: by the time the value
    /// is a DateTime the original offset is gone and the day is already wrong. DateTimeOffset keeps
    /// the written wall-clock alongside its offset, so <c>.DateTime.Date</c> is the day CMI actually
    /// wrote.
    /// </para>
    /// <para>
    /// The wire shape is unchanged - this only affects how the same JSON string is interpreted, and
    /// it accepts everything the field accepted before ("2026-07-15", "...T00:00:00Z",
    /// "...+02:00", naive).
    /// </para>
    /// </remarks>
    public class CalendarDateJsonConverter : JsonConverter<DateTime?>
    {
        public override DateTime? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException("businessDate must be a date string.");
            }

            var raw = reader.GetString();

            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            // Offset-bearing or "Z": keep the wall-clock as written, never converted.
            if (DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var offsetValue))
            {
                return DateTime.SpecifyKind(offsetValue.DateTime.Date, DateTimeKind.Unspecified);
            }

            // Plain "2026-07-15" and other naive forms.
            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
            {
                return DateTime.SpecifyKind(value.Date, DateTimeKind.Unspecified);
            }

            throw new JsonException($"businessDate '{raw}' is not a valid date.");
        }

        public override void Write(Utf8JsonWriter writer, DateTime? value, JsonSerializerOptions options)
        {
            if (value == null)
            {
                writer.WriteNullValue();
                return;
            }

            writer.WriteStringValue(value.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        }
    }
}
