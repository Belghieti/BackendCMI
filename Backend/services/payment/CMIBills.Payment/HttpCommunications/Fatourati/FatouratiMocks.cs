using CMIBills.Payment.HttpCommunications.Fatourati.AggregatorFatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using CMIBills.Payment.Services.FatouratiApiClients;
using Serilog.Core;
using System.Transactions;
using TransactionStatus = CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus.TransactionStatus;

namespace CMIBills.Payment.HttpCommunications.Fatourati
{
    public static class FatouratiMocks
    {

        public static GetImpayesResponse GetImpayesMock(GetImpayesRequest request)
        {
            var unpaidItems = new List<ImpayeParam>
            {
                new ImpayeParam
                {
                    IdArticle = $"FACT_2024_06_{new Random().Next(100, 999)}",
                    Description = "Facture REDAL Eau/Electricité Juin 2024",
                    DateFacture = "20240701",
                    PrixTTC = 200,
                    TypeArticle = 0
                }
            };

            var totalAmount = unpaidItems.Sum(item => item.PrixTTC);

            var globalParams = new List<GlobalParam>
            {
                new GlobalParam
                {
                    Libelle = "Nom du Client",
                    NomChamp = "clientName",
                    ValeurChamp = "M. KARIM ALAOUI"
                },
                new GlobalParam
                {
                    Libelle = "N° Contrat",
                    NomChamp = "",
                    ValeurChamp = ""
                }
            };

            return new GetImpayesResponse
            {
                DateServeur = DateTime.Now.ToString("yyyyMMddHHmmss"),
                RefTxFatourati = request.RefTxFatourati,
                CodeRetour = "000",
                Msg = "Impayés récupérés avec succès",
                MontantTotalTTC = totalAmount,
                NbreCreances = unpaidItems.Count,
                CodeDevise = "504",
                ImpayesParams = unpaidItems,
                GlobalParams = globalParams,
                TypeFrais = "forfait",
                ValeurFrais = "5.00",
                SeuilMinimal = "0.00"
            };
        }

        public static SetConfirmationResponse SetConfirmationMock(SetConfirmationRequest request)
        {
            return new SetConfirmationResponse
            {
                DateServeur = DateTime.Now.ToString("yyyyMMddHHmmss"),
                RefTxSysPmt = request.RefTxSysPmt,
                CodeRetour = "000",
                Msg = "Confirmation effectuée avec succès"
            };
        }

        public static SetAnnulationResponse SetAnnulationMock(SetAnnulationRequest request)
        {
            return new SetAnnulationResponse
            {
                DateServeur = DateTime.Now.ToString("yyyyMMddHHmmss"),
                RefTxSysPmt = request.RefTxSysPmt,
                CodeRetour = "000",
                Msg = "Annulation effectuée avec succès"
            };
        }

        public static LastTokenResponseDto GetLastTokenMock(string pdvCode, long terminalId, string serialNumber = null)
        {
            return new LastTokenResponseDto
            {
                MerchantLabel = "Boutique Casa Mock",
                MerchantCode = "100002",
                Store = "100002",
                PdvCode = pdvCode,
                TerminalId = terminalId.ToString(),
                CashierId = "CASH001",
                TokenRef = $"1000020007224",
                QrCode = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAPoAAAD6AQAAAACgl2eQAAACx0lEQVR4Xu2XUY4jIQwF4SJw/1vsUeAiMFWmpfRmpdF8TLw/bUWdDl2RXuxnQ8r+Pv6U95W3eIATD3DiAU78DBil1Dla63s0birXPV1MBCav0fcCGaXPVXivLmYCfJxcVdj6klqKTQdW81L3Kmhcrf8HgCzVTZ14XAdCYzET4EW1hsI2V6TOWEwEwrTv8Y+r3+N3gROjkCbkUbKCaa/VLGDE51EsV6FzRuO62u1XfB6gOjbs6raPEnmIhVcmoEF0CN3rAGGWbEfa3JlAqXQrj1c8lV1Hch5gesKj3KiQFIVteyZApoaD3PkFxDxDsV/MAxhaZKo5P1uzj/HwUmEi4ON6lYm7rWuA7KZEwE8umayuebWOuUoDhu3adargqDq4O9AyAXPjpkb/Wqpu/UhZTwSmlsEojlLvLds0e4nAcCc5+SlXsbbdOxOB7cyqi1XtqmfOoatnAqxVx/lS7YqMhdpEIBKzdSn1mVi3RR/fMpkAoBBoqJT0RJa4uTfOx4FtktzUQyT2cZxupeYBmpanMcpL1Cni/is+DrB5aBXGJ1ME7zrSI1eZAOescnJTTQ+Sw7qqzALU1I5hLok+xTmJQNgEoHvfZ/BV/yQCnHEtl/LO+7B/o1ZpwHByaBlLdLJED6+XyAwAach0boCdGbbupk0AHB86FYdQJ7eUpl41pgHL8yUIf33CqO5x3e8lAp6qlNU8ZkQDV+WGyizASd6dF9jGDJGtomdVmQXE8aKHcbZusZP+LlYCUCSaq6VZONc8+CYCMcRKp2WXW5kDjc/nlJMFGNN1jULRUOl3XqZNAGIT66doE66E4HFz9ecB1LjMJkKpnGNmS52ZQEgyNyG3WiiimqlMIKaIk5w3Oted3eepwDJNFMvGLc6Pa4qlAVuHMsma0UMdY+3VvAmAJTJLzX/GTDHnOZJfIhOA7+IBTjzAiQc48QvAFw7kKYXadu3+AAAAAElFTkSuQmCC",
                TotalAmount = 5000,
                Currency = "504",
                SerialNumber = serialNumber,
                PaymentMethod = "1",
                PaymentMode = "TPE_PUSH",
                OrderId = "01",
                CreancierId = "9999",
                CreanceId = "05"
            };
        }

        public static GenerateTokenResponseDto GetGenerateTokenMock(string merchantCode, string storeCode, GenerateTokenRequestDto request)
        {
            return new GenerateTokenResponseDto { OrderId = request.OrderId, Status = "CREATED", TokenRef = Guid.NewGuid().ToString() };
        }

        public static TransactionStatusResponseDto GetTransactionStatusMock(string refTxFatourati, string refTxSysPmt)
        {
            // Simulate different statuses based on the last digit of refTxFatourati
            var lastDigit = int.Parse(refTxFatourati.Substring(refTxFatourati.Length - 1));
            string status;

            switch (lastDigit % 4)
            {
                case 0:
                    status = TransactionStatus.REGLEE;
                    break;
                case 1:
                    status = TransactionStatus.EN_ATTENTE_DE_PAIEMENT;
                    break;
                case 2:
                    status = TransactionStatus.ANNULEE;
                    break;
                default:
                    status = TransactionStatus.AUTORISEE;
                    break;
            }

            var now = DateTime.Now;
            var dateStatut = now.ToString("yyyyMMddHHmmss");
            var codeReconciliation = now.ToString("yyyyMMdd");

            return new TransactionStatusResponseDto
            {
                Statut = status,
                DateStatut = dateStatut,
                CodeReconciliation = codeReconciliation,
                RefReglement = $"REG{new Random().Next(100000, 999999)}",
                MontantTotalTTC = 250.50m + (lastDigit * 10),
                RefTxFatourati = refTxFatourati,
                RefTxSysPmt = refTxSysPmt
            };
        }
    }
}
