using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Enums.Payments;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiStatus;
using CMIBills.Payment.Services.Dtos.Payments;
using System.Globalization;
using Volo.Abp;

namespace CMIBills.Payment.Helpers
{
    public static class PaymentHelpers
    {
        public static bool CanTransitionToConfirmation(PaymentStatus? status) =>
            status is PaymentStatus.MethodSelected or PaymentStatus.PushedWaitingApp2App or PaymentStatus.PushedWaitingFatourati;

        public static bool CanTransitionToCancelation(PaymentStatus? status) =>
            status is PaymentStatus.Completed or PaymentStatus.Autorized;

        public static UpdatePaymentStatusDto BuildAnnulationInputFromPayment(Payment.Payments.Payment payment, string merchantBadge = "1")
        {
            var (numAutorisation, codeAutorisation) = ParseRefTxSysPmt(payment.RefTxSysPmt);

            string? empreintPaiement = null;
            if (payment.ExtraProperties != null &&
                payment.ExtraProperties.TryGetValue("EmpreintPaiement", out var epObj))
            {
                empreintPaiement = epObj?.ToString();
            }

            string? last4Digits = null;
            if (payment.ExtraProperties != null &&
                payment.ExtraProperties.TryGetValue("Last4Digits", out var l4Obj))
            {
                last4Digits = l4Obj?.ToString();
            }

            return new UpdatePaymentStatusDto
            {
                PaymentRef = payment.Reference,
                IsSuccess = true,
                MontantTotalTTC = payment.TotalAmount,
                CanalId = payment.PdvCode ?? "",
                DateServeur = DateTime.UtcNow.ToString(PaymentConsts.FatouratiDateFormat),
                CodeAutorisation = codeAutorisation,
                EmpreintPaiement = empreintPaiement,
                NumAutorisationPwcd = numAutorisation,
                MerchantBadge = merchantBadge,
                Last4Digits = last4Digits,
            };
        }

        public static (string? NumAutorisationPwcd, string? CodeAutorisation) ParseRefTxSysPmt(string? refTxSysPmt)
        {
            if (string.IsNullOrWhiteSpace(refTxSysPmt))
                return (null, null);

            // Format: {Prefix}-{NumAutorisationPwcd}-{CodeAutorisation}
            var parts = refTxSysPmt.Split('-', 3);
            if (parts.Length < 3)
                return (null, null);

            return (parts[1], parts[2]);
        }

        public static bool IsConfirmationSuccessCode(string code) =>
            code == PaymentConsts.FatouratiSuccessCode || code == PaymentConsts.FatouratiAlreadyConfirmedCode;

        public static bool IsCancellationSuccessCode(string code) =>
            code == PaymentConsts.FatouratiSuccessCode;

        public static bool IsCreditorErrorCode(string code) =>
            code == PaymentConsts.FatouratiSystemErrorCode
            || code == PaymentConsts.FatouratiSystemCreditorErrorCode
            || code == PaymentConsts.FatouratiTimeoutCreditorCode;

        public static string GenerateReference(Guid id) =>
                $"REF_{id}";

        public static string ToFatouratiAmount(decimal amount)
            => amount.ToString("F2", new CultureInfo("en-EN"));


        public static bool IsStatus(string status, PaymentFatouratiStatus target)
        {
            return status?.Equals(target.ToString(), StringComparison.OrdinalIgnoreCase) == true;
        }

        public static bool IsPaid(string status) =>
            IsStatus(status, PaymentFatouratiStatus.PAID);

        public static bool IsAuthorized(string status) =>
            IsStatus(status, PaymentFatouratiStatus.AUTHORIZED);

        public static bool IsCancelled(string status) =>
            IsStatus(status, PaymentFatouratiStatus.CANCELLED);

        public static bool IsFailed(string status) =>
            IsStatus(status, PaymentFatouratiStatus.REJECTED) ||
            IsStatus(status, PaymentFatouratiStatus.ECHEC);


        public static string ToFatouratiDate(string isoDate)
        {
            if (DateTime.TryParseExact(isoDate, PaymentConsts.AcceptedFatouratiDateFormats,
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var compact))
            {
                return compact.ToString(PaymentConsts.FatouratiDateFormat);
            }

            if (DateTime.TryParse(isoDate, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal, out var parsed))
            {
                return parsed.ToString(PaymentConsts.FatouratiDateFormat);
            }

            throw new FormatException($"Invalid date format: {isoDate}");
        }
        public static string ExtractResponseCode(string empreintePaiement)
        {
            if (string.IsNullOrWhiteSpace(empreintePaiement))
                return string.Empty;

            var parts = empreintePaiement.Split('|');

            return parts.Length > 0 ? parts[0] : string.Empty;
        }

        public static PaymentFlowType MapPaymentModeToFlowType(string paymentMode)
        {
            return paymentMode switch
            {
                PaymentModeCodes.TPE_PUSH => PaymentFlowType.Push,
                PaymentModeCodes.EXTRACTIVE => PaymentFlowType.Extractive,
                PaymentModeCodes.DECLARATIVE => PaymentFlowType.Declarative,
                _ => PaymentFlowType.None
            };
        }

        public static PaymentStatus? MapFatouratiCheckStatusToPaymentStatus(string fatouratiStatus)
        {
            if (string.IsNullOrWhiteSpace(fatouratiStatus))
                return null;

            return fatouratiStatus.ToUpperInvariant() switch
            {
                TransactionStatus.AUTORISEE => PaymentStatus.Autorized,
                TransactionStatus.REGLEE => PaymentStatus.Completed,
                // ANNULEE means "transaction cancelled" (see TransactionStatus.ANNULEE), so it maps
                // to Canceled. It previously mapped to Failed, which was out of step with every
                // other ANNULEE handler in the service - PaymentStatusHandler cancels or rejects it,
                // PaymentOperationExecutor rejects it, ReconciliationHelper cancels it - and none of
                // them ever produced Failed.
                TransactionStatus.ANNULEE => PaymentStatus.Canceled,
                TransactionStatus.EN_ATTENTE_DE_PAIEMENT => PaymentStatus.Pending,
                _ => null
            };
        }

        public static bool CanSyncWithFatourati(PaymentStatus? status)
        {
            if (!status.HasValue)
                return false;

            return status.Value == PaymentStatus.PushedWaitingFatourati ||
                   status.Value == PaymentStatus.PushedWaitingApp2App ||
                   status.Value == PaymentStatus.MethodSelected ||
                   status.Value == PaymentStatus.Pending ||
                   status.Value == PaymentStatus.Autorized;
        }


        public static List<int> ParseStepDelays(string json)
        {
            return System.Text.Json.JsonSerializer.Deserialize<List<int>>(json);
        }

        public static string GenerateRefTxSysPmt(
            Payment.Payments.Payment payment,
            UpdatePaymentStatusDto input)
        {
            if (string.IsNullOrWhiteSpace(input.CodeAutorisation))
                throw new BusinessException(
                    "CODE_AUTORISATION_REQUIRED",
                    "CodeAutorisationPwcd is required to generate RefTxSysPmt");

            var prefix = payment.PaymentMode switch
            {
                PaymentModeCodes.EXTRACTIVE => "E",
                PaymentModeCodes.DECLARATIVE => "D",
                PaymentModeCodes.TPE_PUSH => "P",
                _ => throw new BusinessException(
                    "INVALID_PAYMENT_FLOW",
                    $"Unsupported payment flow type: {payment.PaymentMode}")
            };

            // Final format: E-XXXX / D-XXXX / P-XXXX
            return $"{prefix}-{input.NumAutorisationPwcd}-{input.CodeAutorisation}";
        }


    }
}
