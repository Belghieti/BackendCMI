using CMIBills.MerchantConfiguration.Consts;
using CMIBills.MerchantConfiguration.Services.Dtos.Billers;
using CMIBills.MerchantConfiguration.Services.Dtos.Bills;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;
using CMIBills.Shared.Payments;

namespace CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Helpers
{
    /// <summary>
    /// Builds the three catalogue requests. The TPE sends the platform's INTERNAL payment-method code; the
    /// Fatourati wire code is derived here, by the shared mapper, and nowhere else (ADR-002). This service
    /// used to forward the internal code raw, so its key lookups and the Payment service's disagreed.
    /// </summary>
    public static class FatouratiRequestMapper
    {
        /// <param name="aquereurId">
        /// The merchant identity to transact as — the operator DERIVED from the terminal's PDV (ADR-006,
        /// S1.2). It is both the AquereurID Fatourati authenticates and the first component of the
        /// (AquereurID, TypeCanal, ModeID) triplet that selects the MAC signing secret, so it is a required
        /// argument: this mapper must never be able to lift it out of the request body again.
        /// </param>
        public static GetBillersRequest ToGetBillersRequest(GetBillersWithPaginationRequest input, string aquereurId)
        {
            return new GetBillersRequest
            {
                TypeCanal = FatouratiConsts.DefaultPaymentChannel,       // e.g. "1", "2", "3", "4"
                AquereurID = aquereurId,                // DERIVED from the terminal's PDV, never the request body (ADR-006)
                ModeID = PaymentMethodCodeMapper.ToFatouratiWire(input.PaymentMode), // wire code (ADR-002)
                InternalPaymentMethod = input.PaymentMode,                          // selects the MAC key
                CanalID = input.PdvCode   ,         // link to the pdv insted of the terminal in  old version
                DateServeur =  DateTime.UtcNow.ToString("yyyyMMddHHmmss") ,
                RefTxSysPmt = FatouratiConsts.DefaultRefTxSysPmt,
                CategorieCreance = string.IsNullOrWhiteSpace(input.BillCategory) ? FatouratiConsts.DefaultCategorieCreance : input.BillCategory , 
                MAC = string.Empty, // will be computed later
            };
        }

        /// <param name="aquereurId">
        /// The merchant identity to transact as — the operator DERIVED from the terminal's PDV (ADR-006,
        /// S1.2). It is both the AquereurID Fatourati authenticates and the first component of the
        /// (AquereurID, TypeCanal, ModeID) triplet that selects the MAC signing secret, so it is a required
        /// argument: this mapper must never be able to lift it out of the request body again.
        /// </param>
        public static GetBillsRequest ToGetBillsRequest(GetBillsWithPaginationRequest input, string aquereurId)
        {
            return new GetBillsRequest
            {
                TypeCanal = FatouratiConsts.DefaultPaymentChannel,       // e.g. "1", "2", "3", "4"
                AquereurID = aquereurId,                // DERIVED from the terminal's PDV, never the request body (ADR-006)
                ModeID = PaymentMethodCodeMapper.ToFatouratiWire(input.PaymentMode), // wire code (ADR-002)
                InternalPaymentMethod = input.PaymentMode,                          // selects the MAC key
                CanalID = input.PdvCode,         // link to the terminal
                CreancierID = input.BillerCode,       // assuming BillerCode == CreancierID
                DateServeur = DateTime.UtcNow.ToString("yyyyMMddHHmmss"),
                RefTxSysPmt = FatouratiConsts.DefaultRefTxSysPmt,
                CategorieCreance = string.IsNullOrWhiteSpace(input.BillCategory) ? FatouratiConsts.DefaultCategorieCreance : input.BillCategory,
                MAC = string.Empty, // will be computed later
            };
        }

        /// <param name="aquereurId">
        /// The merchant identity to transact as — the operator DERIVED from the terminal's PDV (ADR-006,
        /// S1.2). It is both the AquereurID Fatourati authenticates and the first component of the
        /// (AquereurID, TypeCanal, ModeID) triplet that selects the MAC signing secret, so it is a required
        /// argument: this mapper must never be able to lift it out of the request body again.
        /// </param>
        public static GetFormsRequest ToGetFormsRequest(FormsRequest input, string aquereurId)
        {
            return new GetFormsRequest
            {
                TypeCanal = FatouratiConsts.DefaultPaymentChannel,       // e.g. "1", "2", "3", "4"
                AquereurID = aquereurId,                // DERIVED from the terminal's PDV, never the request body (ADR-006)
                ModeID = PaymentMethodCodeMapper.ToFatouratiWire(input.PaymentMode), // wire code (ADR-002)
                InternalPaymentMethod = input.PaymentMode,                          // selects the MAC key
                CanalID = input.PdvCode,         // link to the terminal
                CreancierID = input.BillerCode,       // assuming BillerCode == CreancierID
                CreanceID = input.BillCode,           // assuming BillCode == CreanceID
                DateServeur = DateTime.UtcNow.ToString("yyyyMMddHHmmss"),
                RefTxSysPmt = FatouratiConsts.DefaultRefTxSysPmt,
                MAC = string.Empty, // will be computed later
            };
        }
    }
}
