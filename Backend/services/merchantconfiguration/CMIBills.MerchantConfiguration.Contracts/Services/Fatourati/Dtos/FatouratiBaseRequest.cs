using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Fatourati.Dtos
{
    public class FatouratiBaseRequest
    {
        public string TypeCanal { get; set; }
        public string AquereurID { get; set; }

        /// <summary>
        /// The Fatourati WIRE payment-method code — <c>1</c> card, <c>2</c> cash, <c>4</c> cheque. Goes on the SOAP
        /// envelope as <c>&lt;modeID&gt;</c> and into the MAC hash. Produced only by
        /// <c>PaymentMethodCodeMapper.ToFatouratiWire</c> from <see cref="InternalPaymentMethod"/> when the
        /// request is built; never used to select a key (ADR-002).
        /// </summary>
        public string ModeID { get; set; }

        /// <summary>
        /// The platform's INTERNAL payment-method code the request was built from — <c>1</c> card, <c>2</c> QR,
        /// <c>3</c> cash, <c>4</c> cheque. Selects the MAC signing secret, because <c>FatouratiSystemKeys.ModeID</c>
        /// is keyed by the internal code. Never written to the envelope.
        /// </summary>
        public string InternalPaymentMethod { get; set; }

        public string CanalID { get; set; }
        public string DateServeur { get; set; }
        public string RefTxSysPmt { get; set; }
        public string MAC { get; set; }
    }
}
