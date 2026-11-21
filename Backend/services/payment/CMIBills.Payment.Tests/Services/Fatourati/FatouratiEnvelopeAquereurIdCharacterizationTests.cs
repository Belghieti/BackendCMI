// ---------------------------------------------------------------------------------------------
// CHARACTERIZATION TESTS — S0.1 "the AquereurID oracle": the SOAP envelope.
//
// The last hop before the wire. These tests pin the literal element that carries AquereurID into
// the outbound SOAP body, plus the envelope shape around it (prefixes, element order, boolean
// rendering, empty-array form) and — since D7 — the XML escaping of every interpolated value.
//
// These tests describe CURRENT behaviour and are expected to be GREEN.
// A failure means either a real regression or a deliberate change that must be reviewed.
//
// Production under test:
//   services/payment/CMIBills.Payment/HttpCommunications/Fatourati/Helpers/FatouratiEnvelopeBuilder.cs
// ---------------------------------------------------------------------------------------------

using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using CMIBills.Payment.HttpCommunications.Fatourati.Helpers;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using Shouldly;
using Xunit;

namespace CMIBills.Payment.Tests.Services.Fatourati
{
    public class FatouratiEnvelopeAquereurIdCharacterizationTests
    {
        private const string SomeMac = "HmpQOddJVgIK/GvX+ewzlg==";

        private static readonly FatouratiEnvelopeBuilder Builder = new FatouratiEnvelopeBuilder();

        #region ENVELOPE-1 — AquereurID lands in <aquereurID> in all three bodies

        [Fact]
        public void Characterization_BuildGetImpayes_EmitsAquereurIdAndMacElements()
        {
            var request = FatouratiCharacterizationData.NewGetImpayesRequest("987");
            request.MAC = SomeMac;

            var xml = Builder.BuildGetImpayes(request);

            xml.ShouldContain("<aquereurID xsi:type=\"soapenc:string\">987</aquereurID>");
            xml.ShouldContain("<MAC xsi:type=\"xsd:base64Binary\">" + SomeMac + "</MAC>");

            // MAC is emitted first, aquereurID second.
            xml.IndexOf("<MAC ", StringComparison.Ordinal)
               .ShouldBeLessThan(xml.IndexOf("<aquereurID ", StringComparison.Ordinal));

            // getImpayes uses the skel: prefix and the ireq wrapper.
            xml.ShouldContain("<skel:getImpayes ");
            xml.ShouldContain("<ireq xsi:type=\"skel:ImpayesRequest\">");
            xml.ShouldNotContain("<creq ");
        }

        [Fact]
        public void Characterization_BuildSetConfirmation_EmitsAquereurIdAndMacElements()
        {
            var request = FatouratiCharacterizationData.NewSetConfirmationRequest("987");
            request.MAC = SomeMac;

            var xml = Builder.BuildSetConfirmation(request);

            xml.ShouldContain("<aquereurID xsi:type=\"soapenc:string\">987</aquereurID>");
            xml.ShouldContain("<MAC xsi:type=\"xsd:base64Binary\">" + SomeMac + "</MAC>");

            xml.IndexOf("<MAC ", StringComparison.Ordinal)
               .ShouldBeLessThan(xml.IndexOf("<aquereurID ", StringComparison.Ordinal));

            // confirmation uses the impl: prefix and the creq wrapper.
            xml.ShouldContain("<impl:setConfirmation ");
            xml.ShouldContain("<creq xsi:type=\"impl:ConfirmRequest\">");
        }

        [Fact]
        public void Characterization_BuildSetAnnulation_EmitsAquereurIdAndMacElements()
        {
            var request = FatouratiCharacterizationData.NewSetAnnulationRequest("987");
            request.MAC = SomeMac;

            var xml = Builder.BuildSetAnnulation(request);

            xml.ShouldContain("<aquereurID xsi:type=\"soapenc:string\">987</aquereurID>");
            xml.ShouldContain("<MAC xsi:type=\"xsd:base64Binary\">" + SomeMac + "</MAC>");

            xml.ShouldContain("<impl:setAnnulation ");
            xml.ShouldContain("<creq xsi:type=\"impl:AnnulationRequest\">");

            // MerchantBadge and Last4Digits are NOT emitted into the annulation body today.
            xml.ShouldNotContain("merchantBadge");
            xml.ShouldNotContain("last4Digits");
        }

        [Fact]
        public void Characterization_BuildSetConfirmation_RendersTheOtherPinnedFields()
        {
            var request = FatouratiCharacterizationData.NewSetConfirmationRequest("789");
            request.MAC = SomeMac;

            var xml = Builder.BuildSetConfirmation(request);

            xml.ShouldContain("<canalID xsi:type=\"soapenc:string\">PDV001</canalID>");
            xml.ShouldContain("<codeAutorisation xsi:type=\"soapenc:string\">247905</codeAutorisation>");
            xml.ShouldContain("<codeDevise xsi:type=\"soapenc:string\">504</codeDevise>");
            xml.ShouldContain("<codeReconciliation xsi:type=\"soapenc:string\"></codeReconciliation>");
            xml.ShouldContain("<creanceID xsi:type=\"soapenc:string\">01</creanceID>");
            xml.ShouldContain("<creancierID xsi:type=\"soapenc:string\">0001</creancierID>");
            xml.ShouldContain("<dateServeur xsi:type=\"soapenc:string\">20260101120000</dateServeur>");
            xml.ShouldContain("<empreintPaiement xsi:type=\"soapenc:string\">0000</empreintPaiement>");
            xml.ShouldContain("<modeID xsi:type=\"soapenc:string\">1</modeID>");
            xml.ShouldContain("<montantTotalTTC xsi:type=\"soapenc:string\">1000.00</montantTotalTTC>");
            xml.ShouldContain("<refTxSysPmt xsi:type=\"soapenc:string\">P-AUTH-247905</refTxSysPmt>");
            xml.ShouldContain("<refTxFatourati xsi:type=\"soapenc:string\">EXT-1</refTxFatourati>");
            xml.ShouldContain("<typeCanal xsi:type=\"soapenc:string\">9</typeCanal>");
        }

        [Theory]
        [InlineData(true, "1")]
        [InlineData(false, "0")]
        public void Characterization_PaiementTotal_IsRenderedAsOneOrZero(bool paiementTotal, string expected)
        {
            var request = FatouratiCharacterizationData.NewSetConfirmationRequest("789");
            request.PaiementTotal = paiementTotal;

            var xml = Builder.BuildSetConfirmation(request);

            xml.ShouldContain("<paiementTotal xsi:type=\"xsd:boolean\">" + expected + "</paiementTotal>");
        }

        [Fact]
        public void Characterization_EmptyCollections_AreRenderedAsSelfClosingArrayTypeZero()
        {
            var impayes = FatouratiCharacterizationData.NewGetImpayesRequest("789");
            impayes.CreancierVals = new List<CreancierVal>();
            impayes.Params = new List<Param>();

            var impayesXml = Builder.BuildGetImpayes(impayes);

            impayesXml.ShouldContain(
                "<frnVals xsi:type=\"skel:ArrayOfCreancierVals\" soapenc:arrayType=\"skel:CreancierVals[0]\"/>");
            impayesXml.ShouldContain(
                "<params xsi:type=\"skel:ArrayOfCreancierVals\" soapenc:arrayType=\"skel:CreancierVals[0]\"/>");

            var confirmation = FatouratiCharacterizationData.NewSetConfirmationRequest("789");
            var confirmationXml = Builder.BuildSetConfirmation(confirmation);

            confirmationXml.ShouldContain(
                "<listeArticleSelectionne xsi:type=\"impl:ArrayOfListeArticleSelectionne\" " +
                "soapenc:arrayType=\"impl:ListeArticleSelectionne[0]\"/>");
        }

        [Fact]
        public void Characterization_PopulatedCreancierVals_AreRenderedAsItemsWithTheirCount()
        {
            var request = FatouratiCharacterizationData.NewGetImpayesRequest("789");

            var xml = Builder.BuildGetImpayes(request);

            xml.ShouldContain(
                "<frnVals xsi:type=\"skel:ArrayOfCreancierVals\" soapenc:arrayType=\"skel:CreancierVals[2]\">");
            xml.ShouldContain("<nomChamp xsi:type=\"soapenc:string\">token</nomChamp>");
            xml.ShouldContain("<valChamp xsi:type=\"soapenc:string\">TOK-1</valChamp>");
            xml.ShouldContain("<nomChamp xsi:type=\"soapenc:string\">amount</nomChamp>");
            xml.ShouldContain("<valChamp xsi:type=\"soapenc:string\">200</valChamp>");
        }

        #endregion

        #region ENVELOPE-2 — every interpolated value is XML-escaped (D7)

        // -----------------------------------------------------------------------------------------
        // DELIBERATE CHANGE — D7. Re-recorded, not "fixed".
        //
        //   WAS: two characterization tests PINNED the absence of escaping. They asserted that an
        //        AquereurID of <&"789 reached the body verbatim, and that a Param value of
        //        </ireq><injected/> closed the request element early and injected an element into the
        //        envelope. The recorded output was, in both cases, not well-formed XML.
        //   NOW: every interpolated value goes through SecurityElement.Escape, so the same inputs
        //        produce a well-formed document whose element TEXT is the original string.
        //   WHY: AquereurID, the creditor field values and the free-form params are CLIENT-SUPPLIED on
        //        the extractive and declarative flows, and this envelope is what CMI Fatourati receives
        //        and what we sign. A caller could therefore inject markup into a signed request, or
        //        simply corrupt it with an ampersand in a merchant name.
        //
        // The MAC is unaffected: FatouratiMacHelper hashes the RAW field values, and the counterpart
        // verifies against the values ITS parser produces after un-escaping. The golden-MAC
        // characterizations in FatouratiMacAquereurIdCharacterizationTests are the check on that.
        // -----------------------------------------------------------------------------------------

        private static readonly XNamespace Soapenv = "http://schemas.xmlsoap.org/soap/envelope/";
        private static readonly XNamespace Skel = "http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma";

        [Fact]
        public void AquereurIdWithXmlMetacharacters_IsEscaped_AndTheEnvelopeStaysWellFormed()
        {
            var request = FatouratiCharacterizationData.NewGetImpayesRequest("<&\"789");
            request.MAC = SomeMac;

            var xml = Builder.BuildGetImpayes(request);

            // On the wire: escaped.
            xml.ShouldContain("<aquereurID xsi:type=\"soapenc:string\">&lt;&amp;&quot;789</aquereurID>");
            xml.ShouldNotContain("<aquereurID xsi:type=\"soapenc:string\"><&\"789");

            // To the reader on the other side: the value it was given, and a document that parses.
            var ireq = ParseIreq(xml);
            ireq.Element("aquereurID")!.Value.ShouldBe("<&\"789");
            ireq.Element("MAC")!.Value.ShouldBe(SomeMac);
        }

        [Fact]
        public void AParamValueThatClosesTheRequestElement_NoLongerEscapesItsElement()
        {
            var request = FatouratiCharacterizationData.NewGetImpayesRequest("789");
            request.CreancierVals = new List<CreancierVal>();
            request.Params = new List<Param>
            {
                new Param { NomChamp = "note", ValeurChamp = "</ireq><injected/>" }
            };

            var xml = Builder.BuildGetImpayes(request);

            var document = XDocument.Parse(xml);

            // The injected element is not an element: it is text inside the one it tried to break out of.
            document.Descendants("injected").ShouldBeEmpty();
            document.Descendants(Skel + "getImpayes").Single()
                .Descendants("ireq").Count().ShouldBe(1);
            document.Descendants("params").Single()
                .Descendants("valChamp").Single().Value.ShouldBe("</ireq><injected/>");

            // The elements that follow the params block are still inside the request, where they belong.
            ParseIreq(xml).Element("refTxSysPmt").ShouldNotBeNull();
        }

        [Theory]
        [InlineData("<")]
        [InlineData(">")]
        [InlineData("&")]
        [InlineData("\"")]
        [InlineData("'")]
        [InlineData("Épicerie <Chez Ali> & Fils \"SARL\" d'Agadir")]
        public void EveryXmlMetacharacter_RoundTripsThroughAllThreeBodies(string value)
        {
            var impayes = FatouratiCharacterizationData.NewGetImpayesRequest(value);
            impayes.CreancierVals = new List<CreancierVal>
            {
                new CreancierVal { NomChamp = "note", ValeurChamp = value }
            };
            impayes.Params = new List<Param> { new Param { NomChamp = "p", ValeurChamp = value } };
            impayes.Location = value;

            var impayesDoc = XDocument.Parse(Builder.BuildGetImpayes(impayes));
            impayesDoc.Descendants("aquereurID").Single().Value.ShouldBe(value);
            impayesDoc.Descendants("location").Single().Value.ShouldBe(value);
            impayesDoc.Descendants("valChamp").Select(e => e.Value).ShouldAllBe(v => v == value);

            var confirmation = FatouratiCharacterizationData.NewSetConfirmationRequest(value);
            confirmation.CodeReconciliation = value;
            var confirmationDoc = XDocument.Parse(Builder.BuildSetConfirmation(confirmation));
            confirmationDoc.Descendants("aquereurID").Single().Value.ShouldBe(value);
            confirmationDoc.Descendants("codeReconciliation").Single().Value.ShouldBe(value);

            var annulation = FatouratiCharacterizationData.NewSetAnnulationRequest(value);
            var annulationDoc = XDocument.Parse(Builder.BuildSetAnnulation(annulation));
            annulationDoc.Descendants("aquereurID").Single().Value.ShouldBe(value);
        }

        /// <summary>The <c>ireq</c> element of a getImpayes envelope, proving the document parses at all.</summary>
        private static XElement ParseIreq(string xml) =>
            XDocument.Parse(xml)
                .Element(Soapenv + "Envelope")!
                .Element(Soapenv + "Body")!
                .Element(Skel + "getImpayes")!
                .Element("ireq")!;

        #endregion
    }
}
