using System;
using System.Collections.Generic;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;

namespace CMIBills.MerchantConfiguration.HttpCommunications.Fatourati
{
    public static class FatouratiMocks
    {
        public static GetBillersResponse GetBillersMock(GetBillersRequest request, int nbreCreanciers = 1)
        {
            // Define all possible creanciers
            var allCreanciers = new List<ListeCreancier>
        {
            new ListeCreancier
            {
                NomCreancier = "FATOURATI",
                CodeCreancier = "9999",
                DescriptionCreancier = "FATOURATI",
                LogoPath = "/upload/logos/9999.jpg",
                SiteWeb = "http://www.cmi.co.ma",
                Params = new List<Param>
                {
                    new Param { Libelle = null, NomChamp = "publicDomain", ValeurChamp = null },
                    new Param { Libelle = null, NomChamp = "categorieCode", ValeurChamp = null }
                }
            },
            new ListeCreancier
            {
                NomCreancier = "ONEE Water",
                CodeCreancier = "ONEE01",
                DescriptionCreancier = "National Office of Electricity and Water",
                LogoPath = "/logos/onee.png",
                SiteWeb = "https://www.onee.ma",
                Params = new List<Param>
                {
                    new Param { Libelle = "Contract Number", NomChamp = "contractNumber", ValeurChamp = "12345678" },
                    new Param { Libelle = "Client CIN", NomChamp = "cin", ValeurChamp = "AA123456" }
                }
            },
            new ListeCreancier
            {
                NomCreancier = "IAM Maroc Telecom",
                CodeCreancier = "IAM01",
                DescriptionCreancier = "Telecommunication Operator",
                LogoPath = "/logos/iam.png",
                SiteWeb = "https://www.iam.ma",
                Params = new List<Param>
                {
                    new Param { Libelle = "Phone Number", NomChamp = "phoneNumber", ValeurChamp = "0612345678" },
                    new Param { Libelle = "Customer ID", NomChamp = "customerId", ValeurChamp = "987654321" }
                }
            }
        };

            return new GetBillersResponse
            {
                DateServeur = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss"),
                CodeRetour = "000",
                Msg = "SUCCESS",
                NbreCreanciers = nbreCreanciers,
                ListeCreanciers = allCreanciers.GetRange(0, Math.Min(nbreCreanciers, allCreanciers.Count)),
                MAC = "MOCKED-MAC"
            };
        }

        public static GetBillsResponse GetBillsMock(GetBillsRequest request, int nbreCreances = 1)
        {
            var allCreances = new List<ListeCreance>
        {
            new ListeCreance { NomCreance = "Paiement Fatourati 05", CodeCreance = "05" },
            new ListeCreance { NomCreance = "Paiement Fatourati 06", CodeCreance = "06" },
            new ListeCreance { NomCreance = "Paiement Fatourati 07", CodeCreance = "07" },
            new ListeCreance { NomCreance = "Paiement Fatourati 02", CodeCreance = "02" }
        };

            return new GetBillsResponse
            {
                DateServeur = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss"),
                CodeRetour = "000",
                Msg = "SUCCESS",
                NbreCreances = nbreCreances,
                ListeCreances = allCreances.GetRange(0, Math.Min(nbreCreances, allCreances.Count)),
                MAC = "MOCKED-MAC"
            };
        }

        public static GetFormsResponse GetFormsMock(GetFormsRequest request)
        {
            return new GetFormsResponse
            {
                DateServeur = DateTime.UtcNow.ToString("yyyyMMddHHmmss"), // match your format
                CodeRetour = "000",
                Msg = null, // as in your example
                RefTxFatourati = Guid.NewGuid().ToString("N").ToUpper(),
                NbreParams = 2,
                CreancierParams = new List<CreancierParam>
        {
            new CreancierParam
            {
                Libelle = "Token",
                NomChamp = "token",
                TypeChamp = "text",
                ListVals = new List<string>(), // free input
                FormatChamp = "1",
                TailleMin = "1",
                TailleMax = "15",
                Contrainte = "1"
            },
            new CreancierParam
            {
                Libelle = "Montant",
                NomChamp = "amount",
                TypeChamp = "text",
                ListVals = new List<string>(), // free input
                FormatChamp = "1",
                TailleMin = "1",
                TailleMax = "10",
                Contrainte = "1"
            }
        },
                MAC = "" // can also generate mock MAC if needed
            };
        }



    }
}
