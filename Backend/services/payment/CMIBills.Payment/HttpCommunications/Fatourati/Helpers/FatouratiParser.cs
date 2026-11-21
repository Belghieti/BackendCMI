using Volo.Abp.Application.Services;
using Volo.Abp;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Entities.Payments;
using System.Globalization;
using System.Xml.Linq;
using CMIBills.Payment.Payments;

namespace CMIBills.Payment.HttpCommunications.Fatourati.Helpers
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiParser : ApplicationService, IFatouratiParser
    {
        private readonly ILogger<FatouratiParser> _logger;

        public FatouratiParser(ILogger<FatouratiParser> logger)
        {
            _logger = logger;
        }

        public GetImpayesResponse ParseGetImpayes(string xml)
        {
            try
            {
                var doc = XDocument.Parse(xml);

                // Fatourati response namespace
                var ns = "http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma";

                // Get the getImpayesReturn element
                var responseElement = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "getImpayesReturn");
                if (responseElement == null)
                    throw new InvalidOperationException("Invalid SOAP response format");

                string GetElementValue(XElement parent, string localName)
                {
                    var el = parent.Elements().FirstOrDefault(x => x.Name.LocalName == localName);
                    if (el == null) return null;

                    var isNil = el.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance"))?.Value == "true";
                    return isNil ? null : el.Value;
                }

                var codeRetour = GetElementValue(responseElement, "codeRetour") ?? "999";
                var msg = GetElementValue(responseElement, "msg") ??
                    (codeRetour != PaymentConsts.FatouratiSuccessCode ? "Erreur Fatourati" : "");

                var response = new GetImpayesResponse
                {
                    CodeRetour = codeRetour,
                    Msg = msg,
                    DateServeur = GetElementValue(responseElement, "dateServeur"),
                    RefTxFatourati = GetElementValue(responseElement, "refTxFatourati"),
                    TypeFrais = GetElementValue(responseElement, "typeFrais"),
                    ValeurFrais = GetElementValue(responseElement, "valeurFrais"),
                    SeuilMinimal = GetElementValue(responseElement, "seuilMinimal"),
                    CodeDevise = GetElementValue(responseElement, "codeDevise"),
                    NbreCreances = int.TryParse(GetElementValue(responseElement, "nbreCreances"), out var n) ? n : 0,
                    MontantTotalTTC = decimal.TryParse(
                            GetElementValue(responseElement, "montantTotalTTC"),
                            NumberStyles.Any,
                            CultureInfo.InvariantCulture,
                            out var m
                    ) ? m : 0,
                    GlobalParams = new List<GlobalParam>(),
                    ImpayesParams = new List<ImpayeParam>()
                };

                // Parse GlobalParams if not nil
                var globalParamsEl = responseElement.Elements().FirstOrDefault(x => x.Name.LocalName == "globalParams");
                if (globalParamsEl != null && globalParamsEl.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance"))?.Value != "true")
                {
                    response.GlobalParams = globalParamsEl.Elements().Select(item => new GlobalParam
                    {
                        Libelle = GetElementValue(item, "libelle"),
                        NomChamp = GetElementValue(item, "nomChamp"),
                        ValeurChamp = GetElementValue(item, "valeurChamp")
                    }).ToList();
                }

                // Parse ImpayesParams if not nil
                var impayesEl = responseElement.Elements().FirstOrDefault(x => x.Name.LocalName == "impayesParams");
                if (impayesEl != null && impayesEl.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance"))?.Value != "true")
                {
                    response.ImpayesParams = impayesEl.Elements().Select(item =>
                    {
                        var impaye = new ImpayeParam
                        {
                            IdArticle = GetElementValue(item, "idArticle"),
                            Description = GetElementValue(item, "description"),
                            DateFacture = GetElementValue(item, "dateFacture"),
                            PrixTTC = decimal.TryParse(GetElementValue(item, "prixTTC"),
                                NumberStyles.Any,
                                CultureInfo.InvariantCulture,
                                out var p) ? p : 0,
                            TypeArticle = int.TryParse(GetElementValue(item, "typeArticle"), out var t) ? t : 0,
                            ExtraArticleParams = new List<Param>()
                        };

                        // Per-article extra params (ns1:CreancierVals). Fatourati sends these per article
                        // just like globalParams at the response level; the earlier parser only mapped the
                        // global ones, so any per-article detail was silently dropped and the TPE showed an
                        // incomplete article. Parse them when present (nil is the common case for billers
                        // that carry no per-article detail). Mirrors the globalParams block above.
                        var extraEl = item.Elements().FirstOrDefault(x => x.Name.LocalName == "extraArticleParams");
                        if (extraEl != null && extraEl.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance"))?.Value != "true")
                        {
                            impaye.ExtraArticleParams = extraEl.Elements().Select(ep => new Param
                            {
                                NomChamp = GetElementValue(ep, "nomChamp"),
                                ValeurChamp = GetElementValue(ep, "valeurChamp")
                            }).ToList();
                        }

                        return impaye;
                    }).ToList();
                }

                return response;
            }
            catch (UserFriendlyException)
            {
                throw; // propagate Fatourati errors
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing GetImpayes SOAP response");
                return new GetImpayesResponse
                {
                    CodeRetour = "999",
                    Msg = "Erreur parsing réponse SOAP"
                };
            }
        }

        public SetAnnulationResponse ParseSetAnnulation(string xml)
        {
            try
            {
                var doc = XDocument.Parse(xml);

                // Fatourati response namespace
                var ns = "http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma";

                // Get the setAnnulationReturn element
                var responseElement = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "setAnnulationReturn");
                if (responseElement == null)
                    throw new InvalidOperationException("Invalid SOAP response format");

                string GetElementValue(XElement parent, string localName)
                {
                    var el = parent.Elements().FirstOrDefault(x => x.Name.LocalName == localName);
                    if (el == null) return null;

                    var isNil = el.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance"))?.Value == "true";
                    return isNil ? null : el.Value;
                }

                var codeRetour = GetElementValue(responseElement, "codeRetour") ?? "999";
                var msg = GetElementValue(responseElement, "msg") ??
                    (codeRetour != PaymentConsts.FatouratiSuccessCode ? "Erreur Fatourati" : "");

                var response = new SetAnnulationResponse
                {
                    CodeRetour = codeRetour,
                    Msg = msg,
                    DateServeur = GetElementValue(responseElement, "dateServeur"),
                    RefTxSysPmt = GetElementValue(responseElement, "refTxSysPmt"),
                    MontantTotalTTC = decimal.TryParse(
                        GetElementValue(responseElement, "montantTotalTTC"),
                        NumberStyles.Any,
                        CultureInfo.InvariantCulture,
                        out var m
                    ) ? m : 0,
                    CodeReconciliation = GetElementValue(responseElement, "codeReconciliation"),
                    CodeAutorisation = GetElementValue(responseElement, "codeAutorisation"),
                    RefReglement = GetElementValue(responseElement, "refReglement"),
                    CodeDevise = GetElementValue(responseElement, "codeDevise")
                };

                // Parse Params if not nil
                var paramsEl = responseElement.Elements().FirstOrDefault(x => x.Name.LocalName == "params");
                if (paramsEl != null && paramsEl.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance"))?.Value != "true")
                {
                    response.Params = paramsEl.Elements().Select(item => new Param
                    {
                        NomChamp = GetElementValue(item, "nomChamp"),
                        ValeurChamp = GetElementValue(item, "valeurChamp")
                    }).ToList();
                }

                return response;
            }
            catch (UserFriendlyException)
            {
                throw; // propagate Fatourati errors
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing SetAnnulation SOAP response");
                return new SetAnnulationResponse
                {
                    CodeRetour = "999",
                    Msg = "Erreur parsing réponse SOAP"
                };
            }
        }

        public SetConfirmationResponse ParseSetConfirmation(string xml)
        {
            try
            {
                var doc = XDocument.Parse(xml);

                // Fatourati response namespace
                var ns = "http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma";

                // Get the setConfirmationReturn element
                var responseElement = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "setConfirmationReturn");
                if (responseElement == null)
                    throw new InvalidOperationException("Invalid SOAP response format");

                string GetElementValue(XElement parent, string localName)
                {
                    var el = parent.Elements().FirstOrDefault(x => x.Name.LocalName == localName);
                    if (el == null) return null;

                    var isNil = el.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance"))?.Value == "true";
                    return isNil ? null : el.Value;
                }

                var codeRetour = GetElementValue(responseElement, "codeRetour") ?? "999";
                var msg = GetElementValue(responseElement, "msg") ??
                    (codeRetour != PaymentConsts.FatouratiSuccessCode ? "Erreur Fatourati" : "");

                var response = new SetConfirmationResponse
                {
                    CodeRetour = codeRetour,
                    Msg = msg,
                    DateServeur = GetElementValue(responseElement, "dateServeur"),
                    RefTxSysPmt = GetElementValue(responseElement, "refTxSysPmt"),
                    MontantTotalTTC = decimal.TryParse(
                        GetElementValue(responseElement, "montantTotalTTC"),
                        NumberStyles.Any,
                        CultureInfo.InvariantCulture,
                        out var m
                    ) ? m : 0,
                    CodeReconciliation = GetElementValue(responseElement, "codeReconciliation"),
                    CodeAutorisation = GetElementValue(responseElement, "codeAutorisation"),
                    RefReglement = GetElementValue(responseElement, "refReglement"),
                    CodeDevise = GetElementValue(responseElement, "codeDevise")
                };

                // Parse Params if not nil
                var paramsEl = responseElement.Elements().FirstOrDefault(x => x.Name.LocalName == "params");
                if (paramsEl != null && paramsEl.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance"))?.Value != "true")
                {
                    response.Params = paramsEl.Elements().Select(item => new Param
                    {
                        NomChamp = GetElementValue(item, "nomChamp"),
                        ValeurChamp = GetElementValue(item, "valeurChamp")
                    }).ToList();
                }

                return response;
            }
            catch (UserFriendlyException)
            {
                throw; // propagate Fatourati errors
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing SetConfirmation SOAP response");
                return new SetConfirmationResponse
                {
                    CodeRetour = "999",
                    Msg = "Erreur parsing réponse SOAP"
                };
            }
        }
    }
}
