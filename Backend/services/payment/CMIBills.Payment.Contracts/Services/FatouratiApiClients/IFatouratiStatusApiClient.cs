using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.FatouratiApiClients
{
    public interface IFatouratiStatusApiClient
    {
        /// <summary>
        /// Consults the status of a Fatourati transaction
        /// </summary>
        /// <param name="refTxFatourati">Transaction number (must be exactly 12 characters)</param>
        /// <param name="refTxSysPmt">Payment system reference number (max 50 characters)</param>
        /// <returns>Transaction status information including status, dates, amounts, and reconciliation details</returns>
        /// <exception cref="Volo.Abp.BusinessException">
        /// Thrown when:
        /// - Required parameters are missing or invalid
        /// - Authentication fails
        /// - Transaction not found (code 903)
        /// - Validation error (code 103)
        /// - Technical error (code 909)
        /// - Network or timeout errors occur
        /// </exception>
        
        Task<TransactionStatusResponseDto> ConsultTransactionStatusAsync(
            string refTxFatourati,
            string refTxSysPmt);
    }
}
