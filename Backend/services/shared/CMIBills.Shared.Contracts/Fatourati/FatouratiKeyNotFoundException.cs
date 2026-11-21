using Volo.Abp;

namespace CMIBills.Shared.Fatourati
{
    /// <summary>
    /// Thrown when no active Fatourati secret key exists for the
    /// requested (AquereurID, TypeCanal, ModeID) triplet.
    /// </summary>
    public class FatouratiKeyNotFoundException : BusinessException
    {
        public FatouratiKeyNotFoundException(string aquereurID, string typeCanal, string modeID)
            : base("FATOURATI_SYSTEM_KEY_NOT_FOUND")
        {
            WithData("AquereurID", aquereurID)
                .WithData("TypeCanal", typeCanal)
                .WithData("ModeID", modeID);
        }
    }
}
