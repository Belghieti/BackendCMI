using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;
using CMIBills.MerchantConfiguration.Consts;
using System.Xml.Linq;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Helpers
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiParser :ApplicationService, IFatouratiParser
    {
        private readonly ILogger<FatouratiParser> _logger;

        public FatouratiParser(ILogger<FatouratiParser> logger)
        {
            _logger = logger;
        }

        public GetBillersResponse ParseGetBillers(string xml)
        {
            try
            {
                var doc = XDocument.Parse(xml);

                // Fatourati response namespace
                var ns = "http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma";

                // Get the getImpayesReturn element
                var responseElement = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "getListCreanciersReturn");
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
                if (codeRetour != FatouratiConsts.FatouratiSuccessCode)
                {
                    var msg = GetElementValue(responseElement, "msg") ?? "Erreur Fatourati";
                    throw new UserFriendlyException($"Fatourati error: {codeRetour} - {msg}");
                }

                var response = new GetBillersResponse
                {
                    CodeRetour = codeRetour,
                    Msg = GetElementValue(responseElement, "msg"),
                    DateServeur = GetElementValue(responseElement, "dateServeur"),
                    NbreCreanciers = int.TryParse(GetElementValue(responseElement, "nbreCreanciers"), out var n) ? n : 0,
                    ListeCreanciers = new List<ListeCreancier>(),
                };

                // Parse listeCreanciers if not nil
                var creanciersEl = responseElement.Elements().FirstOrDefault(x => x.Name.LocalName == "listeCreanciers");
                if (creanciersEl != null && creanciersEl.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance"))?.Value != "true")
                {
                    response.ListeCreanciers = creanciersEl.Elements().Select(item => new ListeCreancier
                    {
                        NomCreancier = GetElementValue(item, "nomCreancier"),
                        CodeCreancier = GetElementValue(item, "codeCreancier"),
                        DescriptionCreancier = GetElementValue(item, "descriptionCreancier"),
                        LogoPath = GetElementValue(item, "logoPath"),
                        SiteWeb = GetElementValue(item, "siteWeb"),

                        Params = item.Elements()
                            .FirstOrDefault(x => x.Name.LocalName == "params")?
                            .Elements()
                            .Select(p => new Param
                            {
                                Libelle = GetElementValue(p, "libelle"),
                                NomChamp = GetElementValue(p, "nomChamp"),
                                ValeurChamp = GetElementValue(p, "valeurChamp")
                            }).ToList() ?? new List<Param>()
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
                _logger.LogError(ex, "Error parsing GetBillers SOAP response");
                return new GetBillersResponse
                {
                    CodeRetour = "908",
                    Msg = "Erreur parsing réponse SOAP"
                };
            }
        }

        public GetBillsResponse ParseGetBills(string xml)
        {
            try
            {
                var doc = XDocument.Parse(xml);

                // Fatourati response namespace
                var ns = "http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma";

                // Get the getImpayesReturn element
                var responseElement = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "getListCreancesReturn");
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
                if (codeRetour != FatouratiConsts.FatouratiSuccessCode)
                {
                    var msg = GetElementValue(responseElement, "msg") ?? "Erreur Fatourati";
                    throw new UserFriendlyException($"Fatourati error: {codeRetour} - {msg}");
                }

                var response = new GetBillsResponse
                {
                    CodeRetour = codeRetour,
                    Msg = GetElementValue(responseElement, "msg"),
                    DateServeur = GetElementValue(responseElement, "dateServeur"),
                    NbreCreances = int.TryParse(GetElementValue(responseElement, "nbreCreances"), out var n) ? n : 0,
                    ListeCreances = new List<ListeCreance>(),
                };

                // Parse listeCreanciers if not nil
                var creancesEl = responseElement.Elements().FirstOrDefault(x => x.Name.LocalName == "listeCreances");
                if (creancesEl != null && creancesEl.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance"))?.Value != "true")
                {
                    response.ListeCreances = creancesEl.Elements().Select(item => new ListeCreance
                    {
                        NomCreance = GetElementValue(item, "nomCreance"),
                        CodeCreance = GetElementValue(item, "codeCreance"),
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
                _logger.LogError(ex, "Error parsing GetBills SOAP response");
                return new GetBillsResponse
                {
                    CodeRetour = "908",
                    Msg = "Erreur parsing réponse SOAP"
                };
            }
        }

        public GetFormsResponse ParseGetForms(string xml)
        {
            try
            {
                var doc = XDocument.Parse(xml);

                // Fatourati response namespace
                var ns = "http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma";

                // Get the getImpayesReturn element
                var responseElement = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "getFormsReturn");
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
                if (codeRetour != FatouratiConsts.FatouratiSuccessCode)
                {
                    var msg = GetElementValue(responseElement, "msg") ?? "Erreur Fatourati";
                    throw new UserFriendlyException($"Fatourati error: {codeRetour} - {msg}");
                }

                var response = new GetFormsResponse
                {
                    CodeRetour = codeRetour,
                    Msg = GetElementValue(responseElement, "msg"),
                    DateServeur = GetElementValue(responseElement, "dateServeur"),
                    NbreParams = int.TryParse(GetElementValue(responseElement, "nbrParams"), out var n) ? n : 0,
                    CreancierParams = new List<CreancierParam>(),
                };

                // Parse creancierParams if not nil
                var creanciersEl = responseElement.Elements().FirstOrDefault(x => x.Name.LocalName == "creancierParams");
                if (creanciersEl != null && creanciersEl.Attribute(XName.Get("nil", "http://www.w3.org/2001/XMLSchema-instance"))?.Value != "true")
                {
                    response.CreancierParams = creanciersEl.Elements().Select(item => new CreancierParam
                    {
                        Libelle = GetElementValue(item, "libelle"),
                        NomChamp = GetElementValue(item, "nomChamp"),
                        TypeChamp = GetElementValue(item, "typeChamp"),


                        ListVals = item.Elements()
                                .FirstOrDefault(x => x.Name.LocalName == "listVals")?
                                .Elements()
                                .Select(p => p.Value)
                                .ToList()
                                ?? new List<string>(),


                        FormatChamp = GetElementValue(item, "formatChamp"),
                        TailleMin = GetElementValue(item, "tailleMin"),
                        TailleMax = GetElementValue(item, "tailleMax"),
                        Contrainte = GetElementValue(item, "contrainte")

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
                _logger.LogError(ex, "Error parsing GetForms SOAP response");
                return new GetFormsResponse
                {
                    CodeRetour = "908",
                    Msg = "Erreur parsing réponse SOAP"
                };
            }
        }
    }
}
