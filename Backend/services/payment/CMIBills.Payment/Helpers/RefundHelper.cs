using CMIBills.Payment.Services.Dtos.Refunds;
using System.Text.Json;

namespace CMIBills.Payment.Helpers
{
    public static class RefundHelper
    {
        // SerializeSplit(List<SplitDto>) removed by the refund notify rework: "split" (and its
        // SplitDto) is no longer part of the frozen wire contract, so there is nothing left to
        // serialize. Refund.RefundSplit is kept on the entity/table and is simply passed null.

        // "extraData" is optional on the frozen wire contract, so both the parameter and the
        // result are explicitly nullable: null in, null stored.
        public static string? SerializeMetadata(List<ExtraDataDto>? extraData)
        {
            if (extraData == null || extraData.Count == 0)
                return null;

            return JsonSerializer.Serialize(extraData);
        }

        public static string GenerateRefundReference(Guid id)
        {
            return $"REF-{id.ToString("N").Substring(0, 16).ToUpper()}";
        }
    }
}
