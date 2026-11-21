
using CMIBills.Payment;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Payment.Services.Dtos.Payments;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;
using Volo.Abp.Validation;

namespace CMIBills.Payment.Payments.Validations
{
        public class PaymentValidation : ITransientDependency
        {
            private readonly ICurrentUser _currentUser;
            private readonly ILogger<PaymentValidation> _logger;

            public PaymentValidation(ICurrentUser currentUser, ILogger<PaymentValidation> logger)
            {
                _currentUser = currentUser;
                _logger = logger;
            }

            public async Task ValidateCreatePaymentRequestAsync(CreatePaymentRequest input)
            {
                if (input == null)
                    throw new ArgumentNullException(nameof(input), "Payment request cannot be null");

                var validationResults = new List<ValidationResult>();
                var validationContext = new ValidationContext(input);

                if (!Validator.TryValidateObject(input, validationContext, validationResults, true))
                {
                    var errorMessage = string.Join("; ", validationResults.Select(v => v.ErrorMessage));
                    throw new AbpValidationException("Payment request validation failed", validationResults);
                }

                // Additional business validations
                ValidateBasicRequirements(input);
                ValidateArticles(input.Articles);
            }

            public async Task<Guid> GetValidatedTerminalIdAsync()
            {
                var terminalIdClaim = _currentUser.FindClaim("terminal_id")?.Value;

                if (string.IsNullOrWhiteSpace(terminalIdClaim))
                {
                    _logger.LogWarning("Terminal ID claim is missing for user: {UserId}", _currentUser.Id);
                    throw new UserFriendlyException(
                        code: PaymentErrorCodes.VALIDATION_TERMINAL_REFERENCE_NOT_FOUND,
                        message: "Terminal reference is not found in user context");
                }

                if (!Guid.TryParse(terminalIdClaim, out var terminalId))
                {
                    _logger.LogWarning("Invalid terminal ID format: {TerminalId} for user: {UserId}",
                        terminalIdClaim, _currentUser.Id);
                    throw new UserFriendlyException(
                        code: PaymentErrorCodes.VALIDATION_TERMINAL_REFERENCE_INVALID,
                        message: "Terminal reference format is invalid");
                }

                return terminalId;
            }


            public void ValidateTotalAmountConsistency(CreatePaymentRequest input)
            {
                if (input.Articles == null || !input.Articles.Any())
                    return;

                var articlesSum = input.Articles.Sum(a => a.PrixTTC);
                var tolerance = 0.00m; // Allow small rounding differences

                if (Math.Abs(input.TotalAmountTTC - articlesSum) > tolerance)
                {
                    _logger.LogWarning("Total amount mismatch: Expected {ExpectedTotal}, Got {ActualTotal}, Articles Sum: {ArticlesSum}",
                        input.TotalAmountTTC, articlesSum, articlesSum);

                    throw new UserFriendlyException(
                        code: PaymentErrorCodes.VALIDATION_TOTAL_AMOUNT_MISMATCH,
                        message: $"Total amount ({input.TotalAmountTTC:C}) does not match the sum of articles ({articlesSum:C})");
                }
            }

            public PaymentStatus DeterminePaymentStatus(string paymentMode)
            {
                return paymentMode?.ToUpper() switch
                {
                    PaymentMethodCodes.CARD => PaymentStatus.PushedWaitingApp2App,
                    PaymentMethodCodes.FATOURATI => PaymentStatus.PushedWaitingFatourati,
                    _ => PaymentStatus.Pending
                };
            }

            public List<ImpayeParam> MapArticlesWithExtraParams(IEnumerable<ImpayeParam> articles)
            {
                if (articles == null)
                    return new List<ImpayeParam>();

                return articles.Select(cv =>
                {
                    var article = new ImpayeParam
                    {
                        IdArticle = cv.IdArticle,
                        TypeArticle = cv.TypeArticle,
                        Description = cv.Description,
                        DateFacture = cv.DateFacture,
                        PrixTTC = cv.PrixTTC,
                        ExtraArticleParams = cv.ExtraArticleParams
                    };

                    return article;
                }).ToList();
            }

        public void ApplyExtraProperties(CMIBills.Payment.Payments.Payment payment, List<Param> extraProperties)
        {
            if (extraProperties == null || !extraProperties.Any())
                return;

            try
            {
                foreach (var property in extraProperties)
                {
                    if (string.IsNullOrWhiteSpace(property.NomChamp))
                        continue;

                    // Apply extra properties to payment entity
                    // Assuming Payment inherits from ExtensibleObject or similar
                    payment.SetProperty(property.NomChamp, property.ValeurChamp);
                }

                _logger.LogDebug("Applied {Count} extra properties to payment {PaymentId}",
                    extraProperties.Count, payment.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to apply some extra properties to payment {PaymentId}", payment.Id);
                // Don't throw - extra properties are optional
            }
        }





        public void ValidateEquality(string? expected, string? actual, string code, string message)
        {
            if (!string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
            {
                throw new BusinessException(code, $"{message}. For '{actual}'.");
            }
        }

        public void ValidateAmount(decimal expected, decimal actual, string code, string message)
        {
            if (expected != actual)
            {
                throw new BusinessException(code, $"{message}. For '{actual}'.");
            }
        }

        public void ValidateNotEmpty(string value, string code, string message)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new BusinessException(code, $"{message}. Value cannot be empty.");
            }
        }


        #region Private Helper Methods

        private void ValidateBasicRequirements(CreatePaymentRequest input)
            {
                if (input.TotalAmountTTC <= 0)
                    throw new UserFriendlyException(
                        code: PaymentErrorCodes.VALIDATION_TOTAL_AMOUNT_MUST_BE_GREATER_THAN_ZERO,
                        message: "Total amount must be greater than zero");

                if (input.Articles == null || !input.Articles.Any())
                    throw new UserFriendlyException(
                        code: PaymentErrorCodes.VALIDATION_AT_LEAST_ONE_ARTICLE_REQUIRED,
                        message: "At least one article is required");

            }

            private void ValidateArticles(IEnumerable<ImpayeParam> articles)
            {
                if (articles == null)
                    return;

                foreach (var article in articles)
                {
                    if (string.IsNullOrWhiteSpace(article.IdArticle))
                        throw new UserFriendlyException(
                            code: PaymentErrorCodes.VALIDATION_ARTICLE_ID_REQUIRED,
                            message: "Article ID is required for all articles");

                    if (article.PrixTTC <= 0)
                        throw new UserFriendlyException(
                            code: PaymentErrorCodes.VALIDATION_ARTICLE_PRICE_MUST_BE_GREATER_THAN_ZERO,
                            message: $"Article price must be greater than zero for article {article.IdArticle}");
                }
            }

        #endregion


        public void ValidateQrCode(string? qrCode)
        {
            if (string.IsNullOrWhiteSpace(qrCode))
            {
                throw new UserFriendlyException(
                    code: PaymentErrorCodes.VALIDATION_QR_CODE_NULL_OR_EMPTY,
                    message: "QR code cannot be null or empty");
            }

            // Must start with the expected data URI scheme
            const string prefix = "data:image/png;base64,";
            if (!qrCode.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException(
                    code: PaymentErrorCodes.VALIDATION_QR_CODE_MUST_BE_VALID_BASE64_PNG,
                    message: "QR code must be a valid Base64-encoded PNG image");
            }

            // Validate that the base64 part is decodable
            var base64Part = qrCode.Substring(prefix.Length);

            if (!System.Text.RegularExpressions.Regex.IsMatch(base64Part, @"^[a-zA-Z0-9\+/]*={0,2}$"))
            {
                throw new UserFriendlyException(
                    code: PaymentErrorCodes.VALIDATION_QR_CODE_INVALID_BASE64,
                    message: "QR code is not a valid Base64 string");
            }

            try
            {
                var bytes = Convert.FromBase64String(base64Part);

                if (bytes == null || bytes.Length == 0)
                {
                    throw new UserFriendlyException(
                        code: PaymentErrorCodes.VALIDATION_QR_CODE_CONTENT_INVALID,
                        message: "QR code content is invalid or empty");
                }
            }
            catch (FormatException)
            {
                throw new UserFriendlyException(
                    code: PaymentErrorCodes.VALIDATION_QR_CODE_INVALID_BASE64,
                    message: "QR code is not a valid Base64 string");
            }
        }



        public bool CheckCreditorHasAnnulationOption(Payment payment)
        {

            if (payment.ExtraProperties != null &&
                payment.ExtraProperties.TryGetValue(CreditorOptionsKeys.IsAnnul, out var valueObj))
            {
                var value = valueObj?.ToString()?.Trim().ToUpperInvariant();
                return value == "A";
            }

            return true;
        }

        public bool CheckCreditorHasRetryAfterTimeoutOption(Payment payment)
        {

            if (payment.ExtraProperties != null &&
                payment.ExtraProperties.TryGetValue(CreditorOptionsKeys.Rejoue, out var valueObj))
            {
                var value = valueObj?.ToString()?.Trim().ToUpperInvariant();
                return value == "1";
            }

            return false;
        }

        public bool CheckCreditorHasConfirmAfterTimeoutOption(Payment payment)
        {

            if (payment.ExtraProperties != null &&
                payment.ExtraProperties.TryGetValue(CreditorOptionsKeys.IsConfTO, out var valueObj))
            {
                var value = valueObj?.ToString()?.Trim().ToUpperInvariant();
                return value == "C";
            }

            return false;
        }

    }
}
