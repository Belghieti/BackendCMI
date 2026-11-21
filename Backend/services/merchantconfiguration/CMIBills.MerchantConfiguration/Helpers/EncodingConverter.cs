using System.Text;
using System.Text.Json;

namespace CMIBills.MerchantConfiguration.Helpers
{
    public class EncodingConverter : System.Text.Json.Serialization.JsonConverter<Encoding>
    {
        public override Encoding Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return Encoding.UTF8; // Default to UTF8
        }

        public override void Write(Utf8JsonWriter writer, Encoding value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value?.WebName ?? "utf-8");
        }
    }
}
