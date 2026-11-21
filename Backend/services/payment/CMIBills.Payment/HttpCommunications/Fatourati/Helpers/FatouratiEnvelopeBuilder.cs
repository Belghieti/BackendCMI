using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using System.Globalization;
using System.Security;
using System.Text;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.Payment.HttpCommunications.Fatourati.Helpers
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiEnvelopeBuilder : ApplicationService, IFatouratiEnvelopeBuilder
    {
        /// <summary>
        /// D7 — XML-escapes a value on its way into the SOAP body.
        ///
        /// <para>
        /// Every string below is interpolated into a raw template, and several of them are
        /// CLIENT-SUPPLIED on the extractive and declarative flows (AquereurID, the creditor field
        /// values, the free-form params). Without this a value carrying <c>&lt; &gt; &amp; " '</c>
        /// either produced a document CMI cannot parse or — for a value containing
        /// <c>&lt;/ireq&gt;</c> — closed the element early and injected markup into the request we
        /// then sign.
        /// </para>
        ///
        /// <para>
        /// Escaping is applied HERE, at serialization, and nowhere else: the MAC is computed by
        /// <c>FatouratiMacHelper</c> over the RAW field values, which is what the counterpart
        /// verifies against after its own parser has un-escaped the body. Escaping the values
        /// before they are hashed would break every signature.
        /// </para>
        /// </summary>
        private static string Xml(string value) =>
            string.IsNullOrEmpty(value) ? string.Empty : SecurityElement.Escape(value);

        public string BuildGetImpayes(GetImpayesRequest request)
        {
            var frnValsXml = BuildCreancierValsXml(request.CreancierVals);
            var paramsXml = BuildParamsXml(request.Params);

            return $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<soapenv:Envelope xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
                  xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
                  xmlns:soapenv=""http://schemas.xmlsoap.org/soap/envelope/""
                  xmlns:skel=""http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma""
                  xmlns:soapenc=""http://schemas.xmlsoap.org/soap/encoding/"">
   <soapenv:Header/>
   <soapenv:Body>
      <skel:getImpayes soapenv:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"">
         <ireq xsi:type=""skel:ImpayesRequest"">
            <MAC xsi:type=""xsd:base64Binary"">{Xml(request.MAC)}</MAC>
            <aquereurID xsi:type=""soapenc:string"">{Xml(request.AquereurID)}</aquereurID>
            <canalID xsi:type=""soapenc:string"">{Xml(request.CanalID)}</canalID>
            <creanceID xsi:type=""soapenc:string"">{Xml(request.CreanceID)}</creanceID>
            <creancierID xsi:type=""soapenc:string"">{Xml(request.CreancierID)}</creancierID>
            <dateServeur xsi:type=""soapenc:string"">{Xml(request.DateServeur)}</dateServeur>
            {frnValsXml}
            <location xsi:type=""soapenc:string"">{Xml(request.Location)}</location>
            <modeID xsi:type=""soapenc:string"">{Xml(request.ModeID)}</modeID>
            <outlet xsi:type=""soapenc:string"">{Xml(request.Outlet)}</outlet>
            {paramsXml}
            <refTxFatourati xsi:type=""soapenc:string"">{Xml(request.RefTxFatourati)}</refTxFatourati>
            <refTxSysPmt xsi:type=""soapenc:string"">{Xml(request.RefTxSysPmt)}</refTxSysPmt>
            <typeCanal xsi:type=""soapenc:string"">{Xml(request.TypeCanal)}</typeCanal>
         </ireq>
      </skel:getImpayes>
   </soapenv:Body>
</soapenv:Envelope>";
        }

        public string BuildSetConfirmation(SetConfirmationRequest request)
        {
            var articlesXml = BuildArticleSelectionneXml(request.ListeArticlesSelectionnes);
            var paramsXml = BuildParamsXml(request.Params);

            // Convert boolean to 1/0
            var paiementTotalValue = request.PaiementTotal ? "1" : "0";

            //decimal montantDecimal = decimal.Parse(request.MontantTotalTTC, CultureInfo.InvariantCulture);

            //// Format using French culture
            //var montantTotalTTC = montantDecimal.ToString("F2", CultureInfo.GetCultureInfo("fr-FR"));

            return $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<soapenv:Envelope xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
                  xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
                  xmlns:soapenv=""http://schemas.xmlsoap.org/soap/envelope/""
                  xmlns:impl=""http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma""
                  xmlns:soapenc=""http://schemas.xmlsoap.org/soap/encoding/"">
   <soapenv:Header/>
   <soapenv:Body>
      <impl:setConfirmation soapenv:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"">
         <creq xsi:type=""impl:ConfirmRequest"">
            <MAC xsi:type=""xsd:base64Binary"">{Xml(request.MAC)}</MAC>
            <aquereurID xsi:type=""soapenc:string"">{Xml(request.AquereurID)}</aquereurID>
            <canalID xsi:type=""soapenc:string"">{Xml(request.CanalID)}</canalID>
            <codeAutorisation xsi:type=""soapenc:string"">{Xml(request.CodeAutorisation)}</codeAutorisation>
            <codeDevise xsi:type=""soapenc:string"">{Xml(request.CodeDevise)}</codeDevise>
            <codeReconciliation xsi:type=""soapenc:string"">{Xml(request.CodeReconciliation)}</codeReconciliation>
            <creanceID xsi:type=""soapenc:string"">{Xml(request.CreanceID)}</creanceID>
            <creancierID xsi:type=""soapenc:string"">{Xml(request.CreancierID)}</creancierID>
            <dateServeur xsi:type=""soapenc:string"">{Xml(request.DateServeur)}</dateServeur>
            <empreintPaiement xsi:type=""soapenc:string"">{Xml(request.EmpreintPaiement)}</empreintPaiement>
            {articlesXml}
            <location xsi:type=""soapenc:string"">{Xml(request.Location)}</location>
            <modeID xsi:type=""soapenc:string"">{Xml(request.ModeID)}</modeID>
            <montantTotalTTC xsi:type=""soapenc:string"">{Xml(request.MontantTotalTTC)}</montantTotalTTC>
            <outlet xsi:type=""soapenc:string"">{Xml(request.Outlet)}</outlet>
            <paiementTotal xsi:type=""xsd:boolean"">{paiementTotalValue}</paiementTotal>
            {paramsXml}
            <refTxFatourati xsi:type=""soapenc:string"">{Xml(request.RefTxFatourati)}</refTxFatourati>
            <refTxSysPmt xsi:type=""soapenc:string"">{Xml(request.RefTxSysPmt)}</refTxSysPmt>
            <typeCanal xsi:type=""soapenc:string"">{Xml(request.TypeCanal)}</typeCanal>
         </creq>
      </impl:setConfirmation>
   </soapenv:Body>
</soapenv:Envelope>";
        }


        #region XML Helper Methods

        private string BuildCreancierValsXml(List<CreancierVal> creancierVals)
        {
            if (creancierVals == null || !creancierVals.Any())
                return "<frnVals xsi:type=\"skel:ArrayOfCreancierVals\" soapenc:arrayType=\"skel:CreancierVals[0]\"/>";

            var sb = new StringBuilder();
            sb.AppendLine($"<frnVals xsi:type=\"skel:ArrayOfCreancierVals\" soapenc:arrayType=\"skel:CreancierVals[{creancierVals.Count}]\">");

            foreach (var val in creancierVals)
            {
                sb.AppendLine("  <item xsi:type=\"skel:CreancierVals\">");
                sb.AppendLine($"    <nomChamp xsi:type=\"soapenc:string\">{Xml(val.NomChamp)}</nomChamp>");
                sb.AppendLine($"    <valChamp xsi:type=\"soapenc:string\">{Xml(val.ValeurChamp)}</valChamp>");
                sb.AppendLine("  </item>");
            }

            sb.AppendLine("</frnVals>");
            return sb.ToString();
        }


        private string BuildParamsXml(List<Param> parameters)
        {
            if (parameters == null || !parameters.Any())
                return "<params xsi:type=\"skel:ArrayOfCreancierVals\" soapenc:arrayType=\"skel:CreancierVals[0]\"/>";

            var sb = new StringBuilder();
            sb.AppendLine($"<params xsi:type=\"skel:ArrayOfCreancierVals\" soapenc:arrayType=\"skel:CreancierVals[{parameters.Count}]\">");

            foreach (var param in parameters)
            {
                sb.AppendLine("  <item xsi:type=\"skel:CreancierVals\">");
                sb.AppendLine($"    <nomChamp xsi:type=\"soapenc:string\">{Xml(param.NomChamp)}</nomChamp>");
                sb.AppendLine($"    <valChamp xsi:type=\"soapenc:string\">{Xml(param.ValeurChamp)}</valChamp>");
                sb.AppendLine("  </item>");
            }

            sb.AppendLine("</params>");
            return sb.ToString();
        }

        private string BuildArticleSelectionneXml(List<ArticleSelectionne> articles)
        {
            if (articles == null || !articles.Any())
                return "<listeArticleSelectionne xsi:type=\"impl:ArrayOfListeArticleSelectionne\" soapenc:arrayType=\"impl:ListeArticleSelectionne[0]\"/>";

            var sb = new StringBuilder();
            sb.AppendLine($"<listeArticleSelectionne xsi:type=\"impl:ArrayOfListeArticleSelectionne\" soapenc:arrayType=\"impl:ListeArticleSelectionne[{articles.Count}]\">");

            foreach (var article in articles)
            {
                sb.AppendLine("  <item xsi:type=\"impl:ListeArticleSelectionne\">");

                // PrixTTC and TypeArticle are numeric properties, not strings: they cannot carry markup.
                sb.AppendLine($"    <idArticle xsi:type=\"soapenc:string\">{Xml(article.IdArticle)}</idArticle>");
                sb.AppendLine($"    <prixTTC xsi:type=\"soapenc:string\">{article.PrixTTC}</prixTTC>");
                sb.AppendLine($"    <typeArticle xsi:type=\"xsd:int\">{article.TypeArticle}</typeArticle>");

                sb.AppendLine("  </item>");
            }

            sb.AppendLine("</listeArticleSelectionne>");
            return sb.ToString();
        }

        public string BuildSetAnnulation(SetAnnulationRequest request)
        {
            var articlesXml = BuildArticleSelectionneXml(request.ListeArticlesSelectionnes);
            var paramsXml = BuildParamsXml(request.Params);

            // Convert boolean to 1/0
            var paiementTotalValue = request.PaiementTotal ? "1" : "0";

            return $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<soapenv:Envelope xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
                  xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
                  xmlns:soapenv=""http://schemas.xmlsoap.org/soap/envelope/""
                  xmlns:impl=""http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma""
                  xmlns:soapenc=""http://schemas.xmlsoap.org/soap/encoding/"">
   <soapenv:Header/>
   <soapenv:Body>
      <impl:setAnnulation soapenv:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"">
         <creq xsi:type=""impl:AnnulationRequest"">
            <MAC xsi:type=""xsd:base64Binary"">{Xml(request.MAC)}</MAC>
            <aquereurID xsi:type=""soapenc:string"">{Xml(request.AquereurID)}</aquereurID>
            <canalID xsi:type=""soapenc:string"">{Xml(request.CanalID)}</canalID>
            <codeAutorisation xsi:type=""soapenc:string"">{Xml(request.CodeAutorisation)}</codeAutorisation>
            <codeDevise xsi:type=""soapenc:string"">{Xml(request.CodeDevise)}</codeDevise>
            <codeReconciliation xsi:type=""soapenc:string"">{Xml(request.CodeReconciliation)}</codeReconciliation>
            <creanceID xsi:type=""soapenc:string"">{Xml(request.CreanceID)}</creanceID>
            <creancierID xsi:type=""soapenc:string"">{Xml(request.CreancierID)}</creancierID>
            <dateServeur xsi:type=""soapenc:string"">{Xml(request.DateServeur)}</dateServeur>
            <empreintPaiement xsi:type=""soapenc:string"">{Xml(request.EmpreintPaiement)}</empreintPaiement>
            {articlesXml}
            <location xsi:type=""soapenc:string"">{Xml(request.Location)}</location>
            <modeID xsi:type=""soapenc:string"">{Xml(request.ModeID)}</modeID>
            <montantTotalTTC xsi:type=""soapenc:string"">{Xml(request.MontantTotalTTC)}</montantTotalTTC>
            <outlet xsi:type=""soapenc:string"">{Xml(request.Outlet)}</outlet>
            <paiementTotal xsi:type=""xsd:boolean"">{paiementTotalValue}</paiementTotal>
            {paramsXml}
            <refTxFatourati xsi:type=""soapenc:string"">{Xml(request.RefTxFatourati)}</refTxFatourati>
            <refTxSysPmt xsi:type=""soapenc:string"">{Xml(request.RefTxSysPmt)}</refTxSysPmt>
            <typeCanal xsi:type=""soapenc:string"">{Xml(request.TypeCanal)}</typeCanal>
         </creq>
      </impl:setAnnulation>
   </soapenv:Body>
</soapenv:Envelope>";
        }

        #endregion
    }

}
