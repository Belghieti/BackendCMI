using CMIBills.MerchantConfiguration.Enums;

namespace CMIBills.MerchantConfiguration.Helpers
{
    public class ConfigurationHelpers
    {
        public static List<string> ConvertFlowTypeToStringList(int? flowTypeValue)
        {
            if (!flowTypeValue.HasValue || flowTypeValue.Value == 0)
                return new List<string>();

            var flows = new List<string>();
            var flowType = (PaymentFlowType)flowTypeValue.Value;

            if ((flowType & PaymentFlowType.Push) != 0)
                flows.Add("Push");

            if ((flowType & PaymentFlowType.Declarative) != 0)
                flows.Add("Declarative");

            if ((flowType & PaymentFlowType.Extractive) != 0)
                flows.Add("Extractive");

            return flows;
        }
    }
}
