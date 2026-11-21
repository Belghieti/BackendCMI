using CMIBills.Payment;
using CMIBills.Payment.Consts;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Helpers;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.Grpc.Biller;
using CMIBills.Payment.Services.Dtos.Grpc.Form;
using CMIBills.Payment.Services.Dtos.Grpc.Operator;
using CMIBills.Payment.Services.Dtos.Grpc.Pdv;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using CMIBills.Payment.Services.Dtos.Payments;
using CMIBills.Payment.Services.Dtos.QrCode;
using CMIBills.Payment.Validations;
using CMIBills.Shared.Payments;
using NUglify;
using System.Globalization;
using System.Text.Json;
using Volo.Abp;
using Volo.Abp.Data;
using static CMIBills.Payment.Permissions.PaymentPermissions;

namespace CMIBills.Payment.HttpCommunications.Fatourati.Helpers
{
    public static class FatouratiRequestMapper
    {
        public static SetConfirmationRequest ToSetConfirmationRequest(Payments.Payment payment, UpdatePaymentStatusDto input, PdvCompleteInfo pdv)
        {
            // Validate amount consistency
            ValidateAmountConsistency(payment, input);

            // Build Params list
            var paramsList = new List<Param>();

            // Add isEchecAutorisation param if payment is not successful
            if (input.IsSuccess == false)
            {
                paramsList.Add(new Param
                {
                    NomChamp = "isEchecAutorisation",
                    ValeurChamp = "1"
                });
            }
            else
            {
                paramsList.Add(new Param
                {
                    NomChamp = "printMode",
                    ValeurChamp = ((int)pdv.PrintMode).ToString()
                });

                paramsList.Add(new Param
                {
                    NomChamp = "printReceiptType",
                    ValeurChamp = pdv.PrintReceiptTypes
                });

                paramsList.Add(new Param
                {
                    NomChamp = "customerReceipt",
                    ValeurChamp = input.TicketPorteur ?? string.Empty
                });

                paramsList.Add(new Param
                {
                    NomChamp = "merchantReceipt",
                    ValeurChamp = input.TicketCommercant ?? string.Empty
                });
            }


            return new SetConfirmationRequest
            {
                // Base fields (mapped directly from Payment or defaults)
                TypeCanal = string.IsNullOrWhiteSpace(payment.PaymentChannel) ? PaymentConsts.DefaultPaymentChannel : payment.PaymentChannel,
                AquereurID = payment.OperatorCode,        // assuming OperatorCode == AquereurID
                ModeID = PaymentMethodCodeMapper.ToFatouratiWire(payment.PaymentMethod), // wire code (ADR-002)
                InternalPaymentMethod = payment.PaymentMethod,                            // selects the MAC key
                CanalID = string.IsNullOrWhiteSpace(input.CanalId) ? "" : input.CanalId,            // link to the terminal
                DateServeur = string.IsNullOrWhiteSpace(input.DateServeur)
                ? DateTime.UtcNow.ToString(PaymentConsts.FatouratiDateFormat)
                : PaymentHelpers.ToFatouratiDate(input.DateServeur),

                RefTxSysPmt = payment.RefTxSysPmt,
                RefTxFatourati = payment.ExternalRef,
                MAC = string.Empty, // will be computed later

                // Confirmation specific
                CreancierID = payment.CreancierId,        // if you have it in Payment
                CreanceID = payment.CreanceId,            // idem
                MontantTotalTTC = PaymentHelpers.ToFatouratiAmount(input.MontantTotalTTC),  // Use validated amount from input
                ListeArticlesSelectionnes = MapAllArticles(payment.IsTotal, payment.Articles),
                Location = payment.Store,
                Params = paramsList,
                PaiementTotal = payment.IsTotal ?? true,
                CodeReconciliation = payment.CodeReconciliation ?? PaymentConsts.DefaultCodeReconciliation,
                CodeDevise = payment.Currency ?? PaymentConsts.DefaultCurrency,
                CodeAutorisation = string.IsNullOrWhiteSpace(input.CodeAutorisation) ? PaymentConsts.DefaultCodeAutorisation : input.CodeAutorisation,
                EmpreintPaiement = string.IsNullOrWhiteSpace(input.EmpreintPaiement) ? PaymentConsts.DefaultEmpreintPaiement : input.EmpreintPaiement,
            };
        }

        public static SetAnnulationRequest ToSetAnnulationRequest(Payments.Payment payment, UpdatePaymentStatusDto input)
        {
            // Validate amount consistency
            ValidateAmountConsistency(payment, input);

            if (string.IsNullOrWhiteSpace(input.CodeAutorisation))
                throw new UserFriendlyException(
                    "CodeAutorisation is required for annulation.");

            if (string.IsNullOrWhiteSpace(input.EmpreintPaiement))
                throw new UserFriendlyException(
                    "EmpreintPaiement is required for annulation.");

            // Validate merchantBadge
            var merchantBadge = input.MerchantBadge ?? "1";
            if (merchantBadge != "0" && merchantBadge != "1")
                throw new UserFriendlyException(
                    "MerchantBadge must be 0 or 1.");

            // If merchantBadge = 0, last4Digits is required per spec
            if (merchantBadge == "0" && string.IsNullOrWhiteSpace(input.Last4Digits))
                throw new UserFriendlyException(
                    "Last4Digits is required when MerchantBadge is 0.");

            return new SetAnnulationRequest
            {
                // Base fields (mapped directly from Payment or defaults)
                TypeCanal = string.IsNullOrWhiteSpace(payment.PaymentChannel) ? PaymentConsts.DefaultPaymentChannel : payment.PaymentChannel,
                AquereurID = payment.OperatorCode,        // assuming OperatorCode == AquereurID
                ModeID = PaymentMethodCodeMapper.ToFatouratiWire(payment.PaymentMethod), // wire code (ADR-002)
                InternalPaymentMethod = payment.PaymentMethod,                            // selects the MAC key
                CanalID = string.IsNullOrWhiteSpace(input.CanalId) ? "" : input.CanalId,            // link to the terminal
                DateServeur = string.IsNullOrWhiteSpace(input.DateServeur)
                ? DateTime.UtcNow.ToString(PaymentConsts.FatouratiDateFormat)
                : PaymentHelpers.ToFatouratiDate(input.DateServeur),

                RefTxSysPmt = payment.RefTxSysPmt,
                RefTxFatourati = payment.ExternalRef,
                MAC = string.Empty,

                // setAnnulation specific
                CreancierID = payment.CreancierId,
                CreanceID = payment.CreanceId,
                MontantTotalTTC = PaymentHelpers.ToFatouratiAmount(input.MontantTotalTTC),
                ListeArticlesSelectionnes = MapAllArticles(payment.IsTotal, payment.Articles),
                Location = payment.Store,
                Params = new List<Param>(),
                PaiementTotal = payment.IsTotal ?? true,
                CodeReconciliation = payment.CodeReconciliation ?? PaymentConsts.DefaultCodeReconciliation,
                CodeDevise = payment.Currency ?? PaymentConsts.DefaultCurrency,
                CodeAutorisation = input.CodeAutorisation,
                EmpreintPaiement = input.EmpreintPaiement,

                // New fields per CMI spec
                MerchantBadge = merchantBadge,
                Last4Digits = input.Last4Digits,
            };
        }

        public static GetImpayesRequest MapPaymentToFatouratiRequest(Payments.Payment payment)
        {
            // Format date as YYYYMMDDhhmmss
            var dateServeur = DateTime.UtcNow.ToString("yyyyMMddHHmmss");

            var request = new GetImpayesRequest
            {
                TypeCanal = string.IsNullOrWhiteSpace(payment.PaymentChannel) ? PaymentConsts.DefaultPaymentChannel : payment.PaymentChannel,
                AquereurID = payment.OperatorCode ?? "", // MerchantCode
                ModeID = PaymentMethodCodeMapper.ToFatouratiWire(payment.PaymentMethod), // wire code (ADR-002)
                InternalPaymentMethod = payment.PaymentMethod,                            // selects the MAC key
                CanalID = payment.PdvCode ?? "",   // external terminal ID
                DateServeur = dateServeur,
                RefTxSysPmt = "",                   
                CreancierID = payment.CreancierId ?? "",
                CreanceID = payment.CreanceId ?? "",
                RefTxFatourati = "",
                Outlet = payment.Store ?? "",         // optional, acceptor ID
                Location = payment.Store ?? "",        // optional, terminal location
                CreancierVals = new List<CreancierVal>
                {
                    new CreancierVal { NomChamp = "token", ValeurChamp = payment.TransactionRef ?? "" },
                    new CreancierVal { NomChamp = "amount", ValeurChamp = payment.TotalAmount.ToString() }
                }
            };

            return request;
        }


        public static GetImpayesResponse MapPaymentToFatouratiResponse(
            Payments.Payment payment,
            InitiatePaymentDto input,
            PdvCompleteInfo pdvInfo,
            OperatorCompleteInfo operatorInfo,
            BillerCompleteInfo billerInfo)
        {
            // Format date as YYYYMMDDhhmmss
            var dateServeur = DateTime.UtcNow.ToString("yyyyMMddHHmmss");

            var feeAmount = 0m;
            var globalParams = new List<GlobalParam>
            {
                new GlobalParam { NomChamp = "token", ValeurChamp = payment.TransactionRef ?? "" },
                new GlobalParam { NomChamp = "qr", ValeurChamp = payment.QrCode },
                // Enhanced fields for TPE
                new GlobalParam { NomChamp = "orderId", ValeurChamp = input.OrderId },
                new GlobalParam { NomChamp = "billerCode", ValeurChamp = input.CreancierId },
                new GlobalParam { NomChamp = "storeCode", ValeurChamp = input.Store },
                new GlobalParam { NomChamp = "feeAmount", ValeurChamp = feeAmount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) },
                new GlobalParam { NomChamp = "totalAmountWithFees", ValeurChamp = (payment.TotalAmount + feeAmount).ToString("F2", System.Globalization.CultureInfo.InvariantCulture) },
                new GlobalParam { NomChamp = "operatorName", ValeurChamp = operatorInfo?.ActorName ?? "" },
                new GlobalParam { NomChamp = "serviceIdentifier", ValeurChamp = $"{input.CreancierId}-{input.Store}" },
                new GlobalParam { NomChamp = "pdvCode", ValeurChamp = pdvInfo?.ActorCode ?? "" },
                new GlobalParam { NomChamp = "billerName", ValeurChamp = billerInfo?.ActorName ?? "" },
                new GlobalParam { NomChamp = "cashierId", ValeurChamp = input.CashierId }
            };

            var response = new GetImpayesResponse
            {
                RefTxFatourati = "",
                CodeRetour = "000",
                Msg = "QR Code Payment",
                TypeFrais = "",
                DateServeur = dateServeur,
                ValeurFrais = "",
                SeuilMinimal = "",
                GlobalParams = globalParams,
                CodeDevise = payment.Currency,
                NbreCreances = 1,
                MontantTotalTTC = payment.TotalAmount,
                ImpayesParams = new List<ImpayeParam>(),
            };

            return response;
        }

        public static GetImpayesResponse MapPaymentToFatouratiResponse(
            Payments.Payment payment,
            PdvCompleteInfo pdvInfo,
            OperatorCompleteInfo operatorInfo,
            BillerCompleteInfo billerInfo)
        {
            // Format date as YYYYMMDDhhmmss
            var dateServeur = DateTime.UtcNow.ToString("yyyyMMddHHmmss");

            var feeAmount = 0m;
            var globalParams = new List<GlobalParam>
            {
                new GlobalParam { NomChamp = "token", ValeurChamp = payment.TransactionRef ?? "" },
                new GlobalParam { NomChamp = "qr", ValeurChamp = payment.QrCode },
                // Enhanced fields for TPE
                new GlobalParam { NomChamp = "orderId", ValeurChamp = payment.OrderId ?? "" },
                new GlobalParam { NomChamp = "billerCode", ValeurChamp = payment.CreancierId ?? "" },
                new GlobalParam { NomChamp = "storeCode", ValeurChamp = payment.Store ?? "" },
                new GlobalParam { NomChamp = "feeAmount", ValeurChamp = feeAmount.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) },
                new GlobalParam { NomChamp = "totalAmountWithFees", ValeurChamp = (payment.TotalAmount + feeAmount).ToString("F2", System.Globalization.CultureInfo.InvariantCulture) },
                new GlobalParam { NomChamp = "operatorName", ValeurChamp = operatorInfo?.ActorName ?? "" },
                new GlobalParam { NomChamp = "serviceIdentifier", ValeurChamp = $"{payment.CreancierId}-{payment.Store}" },
                new GlobalParam { NomChamp = "pdvCode", ValeurChamp = pdvInfo?.ActorCode ?? "" },
                new GlobalParam { NomChamp = "billerName", ValeurChamp = billerInfo?.ActorName ?? "" },
                new GlobalParam { NomChamp = "cashierId", ValeurChamp = payment.CashierId ?? "" }
            };

            var response = new GetImpayesResponse
            {
                RefTxFatourati = "",
                CodeRetour = "000",
                Msg = "QR Code Payment",
                TypeFrais = "",
                DateServeur = dateServeur,
                ValeurFrais = "",
                SeuilMinimal = "",
                GlobalParams = globalParams,
                CodeDevise = payment.Currency,
                NbreCreances = 1,
                MontantTotalTTC = payment.TotalAmount,
                ImpayesParams = new List<ImpayeParam>(),
            };

            return response;
        }

        public static GetImpayesResponse BuildImpayesResponseFromStoredPayment(Payments.Payment payment)
        {
            // Rebuild the impayés response from data already stored on the payment.
            // No external Fatourati call is made and ExternalRef (refTxFatourati) is reused as-is,
            // so redundant /details calls never regenerate a new refTxFatourati.
            return new GetImpayesResponse
            {
                RefTxFatourati = payment.ExternalRef,
                CodeRetour = "000",
                Msg = "",
                TypeFrais = "",
                DateServeur = DateTime.UtcNow.ToString("yyyyMMddHHmmss"),
                ValeurFrais = "",
                SeuilMinimal = "",
                GlobalParams = ExtractGlobalParamsFromExtraProperties(payment),
                CodeDevise = payment.Currency,
                NbreCreances = 1,
                MontantTotalTTC = payment.TotalAmount,
                ImpayesParams = payment.Articles ?? new List<ImpayeParam>(),
            };
        }

        public static List<GlobalParam> ExtractGlobalParamsFromExtraProperties(Payments.Payment payment)
        {
            // Reverses MapGlobalParamsToExtraProperties: each stored global param is split across
            // "{NomChamp}_Libelle", "{NomChamp}_NomChamp" and "{NomChamp}_ValeurChamp" keys.
            // Read straight from the ExtraProperties dictionary: ABP's GetProperty<T> only supports
            // primitive types and throws on object, and the stored values are plain strings.
            const string nomChampSuffix = "_NomChamp";

            string? ReadExtra(string key) =>
                payment.ExtraProperties.TryGetValue(key, out var value) ? value?.ToString() : null;

            var globalParams = payment.ExtraProperties
                .Where(kvp => kvp.Key.EndsWith(nomChampSuffix, StringComparison.Ordinal))
                .Select(kvp =>
                {
                    var baseKey = kvp.Key.Substring(0, kvp.Key.Length - nomChampSuffix.Length);
                    return new GlobalParam
                    {
                        Libelle = ReadExtra($"{baseKey}_Libelle"),
                        NomChamp = ReadExtra($"{baseKey}_NomChamp"),
                        ValeurChamp = ReadExtra($"{baseKey}_ValeurChamp"),
                    };
                })
                .OrderBy(gp => gp.NomChamp, StringComparer.Ordinal)
                .ToList();

            return globalParams;
        }

        /// <summary>
        /// Maps the impayés consultation request onto the Fatourati wire request.
        /// </summary>
        /// <param name="source">The client request. Its deprecated <c>OperatorCode</c> is NOT read.</param>
        /// <param name="aquereurId">
        /// The merchant identity to transact as — the operator DERIVED from the terminal's PDV
        /// (ADR-006). It is both the AquereurID Fatourati authenticates and the first component of the
        /// (AquereurID, TypeCanal, ModeID) triplet that selects the MAC signing secret, so it is a
        /// required argument: this mapper must never be able to lift it out of the request body again.
        /// </param>
        public static GetImpayesRequest MapImpayesToFatouratiRequest(GetFatouratiImpayesRequest source, string aquereurId)
        {
            var dateServeur = DateTime.UtcNow.ToString("yyyyMMddHHmmss");

            var target = new GetImpayesRequest
            {
                TypeCanal = string.IsNullOrWhiteSpace(source.TypeCanal) ? PaymentConsts.DefaultPaymentChannel : source.TypeCanal,
                AquereurID = aquereurId,
                // The TPE sends the INTERNAL code; QR (2) has no wire equivalent and is refused here (decision Q2).
                ModeID = PaymentMethodCodeMapper.ToFatouratiWire(source.PaymentMode),
                InternalPaymentMethod = source.PaymentMode,
                CanalID = source.PdvCode,       // external terminal ID
                DateServeur = dateServeur,
                CreancierID = source.BillerCode,
                CreanceID = source.BillCode,
                RefTxSysPmt = source.RefTxSysPmt ?? "",     // TokenRef
                RefTxFatourati = source.RefTxFatourati ?? "",
                Outlet = source.Outlet ?? "",         // optional, acceptor ID
                Location = source.PdvCode       // optional, terminal location
            };

            // Map CreancierVals
            if (source.CreancierVals != null && source.CreancierVals.Any())
            {
                foreach (var val in source.CreancierVals)
                {
                    target.CreancierVals.Add(new CreancierVal
                    {
                        NomChamp = val.NomChamp,
                        ValeurChamp = val.ValeurChamp
                    });
                }
            }

            // Map Params
            if (source.Params != null && source.Params.Any())
            {
                foreach (var p in source.Params)
                {
                    target.Params.Add(new Param
                    {
                        NomChamp = p.NomChamp,
                        ValeurChamp = p.ValeurChamp
                    });
                }
            }

            return target;
        }

        public static Payments.Payment MapImpayesToPayment(CreatePaymentRequest request)
        {
            throw new NotImplementedException();
        }


        private static void ValidateAmountConsistency(Payments.Payment payment, UpdatePaymentStatusDto input)
        {
            // Use input.MontantTotalTTC, but validate against payment.TotalAmount
            if (input.MontantTotalTTC == default)
                throw new UserFriendlyException("MontantTotalTTC is required in the input");

            if (payment.TotalAmount != input.MontantTotalTTC)
            {
                throw new UserFriendlyException(
                    $"Amount mismatch: Payment total ({payment.TotalAmount:C}) does not match input amount ({input.MontantTotalTTC:C})");
            }
        }

        private static List<ArticleSelectionne> MapAllArticles(bool? IsTotal, List<ImpayeParam> articles)
        {
            if (articles == null || !articles.Any() || IsTotal.GetValueOrDefault())
                return new List<ArticleSelectionne>();

            return articles.Select(article => new ArticleSelectionne
            {
                IdArticle = article.IdArticle,
                TypeArticle = article.TypeArticle,
                PrixTTC = article.PrixTTC,
            }).ToList();
        }

        public static QrCodeFatouratiRequest MapFromCreatePaymentRequestToCreateQrRequest(CreatePaymentRequest request)
        {
            throw new NotSupportedException();
        }

        

        public static GenerateTokenRequestDto MapFromDeclarePaymentRequestToGenerateTokenRequestDto(
            DeclarePaymentRequest request,
            FormCompleteInfo form,
            List<SystemKeyInfo> systemKeys,
            BillerCompleteInfo biller)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            if (form == null)
            {
                throw new ArgumentNullException(nameof(form));
            }
            if (systemKeys == null)
            {
                throw new ArgumentNullException(nameof(systemKeys));
            }

            // 1. Validate form
            var validationErrors = FormValidation.ValidateForm(request, form);
            if (validationErrors.Any())
            {
                throw new BusinessException(
                    code: PaymentErrorCodes.VALIDATION_FORM_VALIDATION_FAILED,
                    message: "Form validation failed")
                    .WithData("Errors", string.Join("; ", validationErrors));
            }

            // 2. Get system key values
            var systemKeyValues = FormValidation.GetSystemKeyValues(request, form, systemKeys);

            // 3. Get info to show
            var infoToShow = FormValidation.GetInfoToShow(request, form);

            // 4. Get extra data
            var extraData = FormValidation.GetExtraData(request, form);
            if (request.PaymentMode == PaymentMethodCodes.FATOURATI)
            {
                extraData = extraData ?? new List<ExtraDataDto>();
                extraData.Add(new ExtraDataDto
                {
                    Key = "paymentMethod",
                    Value = "fatourati"
                });
            };

            if (request.PaymentMode == PaymentMethodCodes.CHEQUE)
            {
                extraData = extraData ?? new List<ExtraDataDto>();
                extraData.Add(new ExtraDataDto
                {
                    Key = "paymentMethod",
                    Value = "cheque"
                });
            };

            if (request.PaymentMode == PaymentMethodCodes.CASH)
            {
                extraData = extraData ?? new List<ExtraDataDto>();
                extraData.Add(new ExtraDataDto
                {
                    Key = "paymentMethod",
                    Value = "cash"
                });
            }
            ;

            // 5. Extract system key values
            var clientName = systemKeyValues.GetValueOrDefault(SystemKeys.ClientName);
            var clientPhone = systemKeyValues.GetValueOrDefault(SystemKeys.ClientPhone);
            var clientEmail = systemKeyValues.GetValueOrDefault(SystemKeys.ClientEmail);

            var articleId = systemKeyValues.GetValueOrDefault(SystemKeys.ArticleId);
            var articleName = systemKeyValues.GetValueOrDefault(SystemKeys.ArticleName);
            var articleDescription = systemKeyValues.GetValueOrDefault(SystemKeys.ArticleDescription);
            var amount = systemKeyValues.GetValueOrDefault(SystemKeys.ArticleAmount);
            var dueDate = systemKeyValues.GetValueOrDefault(SystemKeys.ArticleDueDate);
            var countryCode = systemKeyValues.GetValueOrDefault(SystemKeys.GeneralCountryCode);
            var currency = systemKeyValues.GetValueOrDefault(SystemKeys.GeneralCurrency);

            // 6. Parse amount
            if (!decimal.TryParse(amount, out var parsedAmount))
            {
                throw new BusinessException($"Invalid amount value: {amount}");
            }



            // 7. Parse due date if provided
            DateTime? parsedDueDate = null;
            if (!string.IsNullOrWhiteSpace(dueDate) && DateTime.TryParse(dueDate, out var tempDueDate))
            {
                parsedDueDate = tempDueDate;
            }

            // 8. Generate OrderId (unique identifier)
            var random = new Random();
            var orderId = string.Concat(Enumerable.Range(0, 15).Select(_ => random.Next(0, 10).ToString()));

            //// Set OrderDate in the expected format
            var orderDateTime = DateTime.UtcNow;
            var orderDate = orderDateTime.ToString("yyyy-MM-ddTHH:mm:ss");

            //// 10. Set ExpirationDate two days from OrderDate
            var expirationDate = parsedDueDate?.ToString("yyyy-MM-ddTHH:mm:ss");

            return new GenerateTokenRequestDto
            {
                OrderDate = orderDate,
                OrderId = orderId,

                Items = new List<ItemDto>
                {
                    new ItemDto
                    {
                        Id = articleId ?? request.BillCode,
                        Amount = parsedAmount,
                        Description = articleDescription ?? articleName ?? "",
                        Due = parsedDueDate.HasValue
                    }
                },

                PaymentType = PaymentConsts.PaymentTypeTotalFatourati.ToUpperInvariant(),
                Language = PaymentConsts.AggregatorDefaultLanguageCode,
                PaymentMode = PaymentMethodCodeMapper.ToAggregatorMode(request.PaymentMode),
                TotalAmount = parsedAmount,
                Currency = string.IsNullOrWhiteSpace(currency)
                    ? PaymentConsts.AggregatorDefaultCurrencyCode
                    : currency,
                CountryCode = countryCode ?? PaymentConsts.AggregatorDefaultCountryCode,

                GenerateQrCode = request.PaymentMode?.Equals(PaymentMethodCodes.FATOURATI, StringComparison.OrdinalIgnoreCase) == true,

                ExpiryDate = expirationDate,

                ClientInfo = new ClientInfoDto
                {
                    Name = clientName,
                    Email = clientEmail,
                    PhoneNumber = clientPhone,
                    InfoToShow = infoToShow
                },

                CashierId = request.TerminalCode,

                // Biller configuration flags
                isCancellable = biller?.IsCancelable ?? false,
                AutoConfirmPayment = biller?.IsAutoConfirmed == true ? 1 : 0,


                OrderLinks = new OrderLinksDto
                {
                    CallbackURL = "",
                    CancelURL = "",
                    CheckStatusURL = "",
                    S2sFailURL = ""
                },

                ExtraData = extraData
            };
        }
    }
}
