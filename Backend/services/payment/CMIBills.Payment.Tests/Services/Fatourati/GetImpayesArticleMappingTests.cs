using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Services.Fatourati
{
    /// <summary>
    /// Guards the getImpayés article mapping. The earlier parser mapped only the response-level
    /// globalParams and silently dropped the PER-ARTICLE extraArticleParams, so the TPE showed an
    /// incomplete article detail whenever a biller carried them. These tests pin both the fix and the
    /// no-regression case (nil extras -> empty list, the common shape).
    /// </summary>
    public class GetImpayesArticleMappingTests
    {
        private readonly FatouratiParser _sut = new(NullLogger<FatouratiParser>.Instance);

        private static string Envelope(string articleExtras) => $@"<?xml version=""1.0"" encoding=""utf-8""?>
<soapenv:Envelope xmlns:soapenv=""http://schemas.xmlsoap.org/soap/envelope/"" xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance"">
 <soapenv:Body>
  <ns1:getImpayesResponse xmlns:ns1=""http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma"">
   <getImpayesReturn>
    <codeRetour>000</codeRetour>
    <montantTotalTTC>51.15</montantTotalTTC>
    <nbreCreances>1</nbreCreances>
    <impayesParams>
     <impayesParams>
      <idArticle>id1</idArticle>
      <description>Assurance auto</description>
      <prixTTC>51.15</prixTTC>
      <typeArticle>2</typeArticle>
      {articleExtras}
     </impayesParams>
    </impayesParams>
   </getImpayesReturn>
  </ns1:getImpayesResponse>
 </soapenv:Body>
</soapenv:Envelope>";

        [Fact]
        public void PopulatedExtraArticleParams_AreMapped_NotDropped()
        {
            var xml = Envelope(@"<extraArticleParams>
                    <extraArticleParams><nomChamp>police</nomChamp><valeurChamp>POL-12345</valeurChamp></extraArticleParams>
                    <extraArticleParams><nomChamp>periode</nomChamp><valeurChamp>2024-Q2</valeurChamp></extraArticleParams>
                  </extraArticleParams>");

            var article = _sut.ParseGetImpayes(xml).ImpayesParams.ShouldHaveSingleItem();

            article.ExtraArticleParams.Count.ShouldBe(2);
            article.ExtraArticleParams[0].NomChamp.ShouldBe("police");
            article.ExtraArticleParams[0].ValeurChamp.ShouldBe("POL-12345");
            article.ExtraArticleParams[1].NomChamp.ShouldBe("periode");
            article.ExtraArticleParams[1].ValeurChamp.ShouldBe("2024-Q2");
        }

        [Fact]
        public void NilExtraArticleParams_YieldEmptyList_And5FieldsStillMap()
        {
            var xml = Envelope(@"<extraArticleParams xsi:nil=""true""/>");

            var article = _sut.ParseGetImpayes(xml).ImpayesParams.ShouldHaveSingleItem();

            article.ExtraArticleParams.ShouldBeEmpty();
            article.IdArticle.ShouldBe("id1");
            article.Description.ShouldBe("Assurance auto");
            article.PrixTTC.ShouldBe(51.15m);
            article.TypeArticle.ShouldBe(2);
        }
    }
}
