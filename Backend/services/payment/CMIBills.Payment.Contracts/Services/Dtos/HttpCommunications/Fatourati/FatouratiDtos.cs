using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati
{
    // Fatourati DTOs
    public class FatouratiBaseRequest
    {
        public string TypeCanal { get; set; } // 1 char (1=GAB, 2=Mobile, 3=Internet, 4=Agence)
        public string AquereurID { get; set; } // 1-3 chars (operator/bank ID)

        /// <summary>
        /// The Fatourati WIRE payment-method code — <c>1</c> card, <c>2</c> cash, <c>4</c> cheque. This is what
        /// goes on the SOAP envelope as <c>&lt;modeID&gt;</c> and into the MAC hash. It is produced only by
        /// <c>PaymentMethodCodeMapper.ToFatouratiWire</c> from <see cref="InternalPaymentMethod"/> when the
        /// request is built; nothing assigns it afterwards, and nothing selects a key by it (ADR-002).
        /// </summary>
        public string ModeID { get; set; }

        /// <summary>
        /// The platform's INTERNAL payment-method code the request was built from — <c>1</c> card, <c>2</c> QR,
        /// <c>3</c> cash, <c>4</c> cheque. Used for one thing: selecting the MAC signing secret, because
        /// <c>FatouratiSystemKeys.ModeID</c> is keyed by the internal code. Never written to the envelope.
        /// </summary>
        public string InternalPaymentMethod { get; set; }

        public string CanalID { get; set; } // 1-20 chars (terminal/agency ID)
        public string DateServeur { get; set; } // YYYYMMDDhhmmss
        public string RefTxSysPmt { get; set; } // 12-char payment system reference
        public string MAC { get; set; } // Message Authentication Code
    }

    
    public class CreancierVal
    {
        public string NomChamp { get; set; } // Field name
        public string ValeurChamp { get; set; } // Field value
    }

    public class Param
    {
        public string NomChamp { get; set; }
        public string ValeurChamp { get; set; }
    }

    

    public class GlobalParam
    {
        public string Libelle { get; set; }
        public string NomChamp { get; set; }
        public string ValeurChamp { get; set; }
    }

    public class ImpayeParam
    {
        public string IdArticle { get; set; }
        public string? Description { get; set; }
        public string? DateFacture { get; set; }
        public decimal PrixTTC { get; set; }
        public int TypeArticle { get; set; } // 0=normal, 1=frais, 2=exigible, 3=timbres
        public List<Param> ExtraArticleParams { get; set; } = new();
    }

    

    public class ArticleSelectionne
    {
        public string IdArticle { get; set; }
        public decimal PrixTTC { get; set; }
        public int TypeArticle { get; set; }
    }

    
}
