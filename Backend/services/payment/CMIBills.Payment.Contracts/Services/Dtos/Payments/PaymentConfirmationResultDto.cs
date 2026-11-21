using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Payments
{
    public class PaymentConfirmationResultDto
    {
        public bool IsSuccess { get; set; }
        public string Code { get; set; }
        public string Message { get; set; }
        public string PaymentRef { get; set; }


        public bool? RequiresTpeAction { get; set; } = false;
        public string? TpeAction { get; set; }
        public string? PaymentStatus { get; set; }


        public static PaymentConfirmationResultDto RequireMonetiqueCancellation(
            string paymentRef,
            string status,
            string code = "REQUIRES_MONETIQUE_CANCELLATION",
            string message = "La transaction nécessite une annulation monétique.")
        {
            return new PaymentConfirmationResultDto
            {
                IsSuccess = false,
                Code = code,
                Message = "La transaction nécessite une annulation monétique.",
                PaymentRef = paymentRef,
                RequiresTpeAction = true,
                TpeAction = "CANCEL_MONETIQUE",
                PaymentStatus = status,
            };
        }

        public static PaymentConfirmationResultDto Pending(
            string paymentRef,
            string status,
            string message = "Réponse du service non reçue, merci de consulter le statut de la transaction.")
        {
            return new PaymentConfirmationResultDto
            {
                IsSuccess = false,
                Code = "PENDING",
                Message = message,
                PaymentRef = paymentRef,
                RequiresTpeAction = true,
                TpeAction = "CONSULT_STATUS",
                PaymentStatus = status
            };
        }

        public static PaymentConfirmationResultDto Success(
            string paymentRef,
            string code,
            string message,
            string status)
        {
            return new PaymentConfirmationResultDto
            {
                IsSuccess = true,
                Code = code,
                Message = message,
                PaymentRef = paymentRef,
                RequiresTpeAction = false,
                PaymentStatus = status
            };
        }



        public static PaymentConfirmationResultDto Failure(
            string paymentRef,
            string code,
            string message,
            string status)
        {
            return new PaymentConfirmationResultDto
            {
                IsSuccess = false,
                Code = code,
                Message = message,
                PaymentRef = paymentRef,
                RequiresTpeAction = false,
                PaymentStatus = status
            };
        }

        public static PaymentConfirmationResultDto Cancelled(
            string paymentRef,
            string status,
            string message = "Transaction annulée")
        {
            return new PaymentConfirmationResultDto
            {
                IsSuccess = false,
                Code = "CANCELLED",
                Message = message,
                PaymentRef = paymentRef,
                RequiresTpeAction = false,
                PaymentStatus = status
            };
        }

        public static PaymentConfirmationResultDto Rejected(
            string paymentRef,
            string code,
            string message,
            string status)
        {
            return new PaymentConfirmationResultDto
            {
                IsSuccess = false,
                Code = code,
                Message = message,
                PaymentRef = paymentRef,
                RequiresTpeAction = false,
                PaymentStatus = status
            };
        }

        public static PaymentConfirmationResultDto CreditorTimeout(string paymentRef)
        {
            return new PaymentConfirmationResultDto
            {
                IsSuccess = false,
                Code = "910",
                Message = "Creditor timeout - requires timeout handling",
                PaymentRef = paymentRef,
                RequiresTpeAction = false,
                PaymentStatus = "Pending"
            };
        }
    }
}
