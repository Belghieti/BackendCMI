using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;
using CMIBills.Payment.Enums.Payments;

namespace CMIBills.Payment.Payments
{
    public abstract class PaymentManagerBase : DomainService
    {
        protected IPaymentRepository _paymentRepository;

        public PaymentManagerBase(IPaymentRepository paymentRepository)
        {
            _paymentRepository = paymentRepository;
        }

        public virtual async Task<Payment> CreateAsync(
        string reference, decimal totalAmount, string? externalRef = null, PaymentStatus? paymentStatus = null, string? currency = null, string? paymentMethod = null, string? paymentMode = null, string? failureReason = null, string? transactionRef = null, string? terminalRef = null, Guid? terminalId = null, Guid? transactionId = null, string? paymentChannel = null, string? operatorCode = null)
        {
            Check.NotNullOrWhiteSpace(reference, nameof(reference));

            // F-44: a payment amount must be strictly positive — reject negative/zero (defence-in-depth;
            // the initiate/complete flow builds the entity directly and validates amounts on its own path).
            if (totalAmount <= 0)
            {
                throw new BusinessException(
                    code: "PAYMENT_INVALID_AMOUNT",
                    message: "Payment amount must be strictly positive.");
            }

            var payment = new Payment(
             GuidGenerator.Create(),
             reference, totalAmount, externalRef, paymentStatus, currency, paymentMethod, paymentMode, failureReason, transactionRef, terminalRef, terminalId, null, null, null, null, null, null, null, null, transactionId, paymentChannel, operatorCode);

            return await _paymentRepository.InsertAsync(payment);
        }

        public virtual async Task<Payment> UpdateAsync(
            Guid id,
            string reference, decimal totalAmount, string? externalRef = null, PaymentStatus? paymentStatus = null, string? currency = null, string? paymentMethod = null, string? paymentMode = null, string? failureReason = null, string? transactionRef = null, string? terminalRef = null, Guid? terminalId = null, Guid? transactionId = null, string? paymentChannel = null, string? operatorCode = null, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(reference, nameof(reference));

            // F-44: a payment amount must be strictly positive — reject negative/zero (defence-in-depth;
            // the initiate/complete flow builds the entity directly and validates amounts on its own path).
            if (totalAmount <= 0)
            {
                throw new BusinessException(
                    code: "PAYMENT_INVALID_AMOUNT",
                    message: "Payment amount must be strictly positive.");
            }

            var payment = await _paymentRepository.GetAsync(id);

            payment.Reference = reference;
            payment.TotalAmount = totalAmount;
            payment.ExternalRef = externalRef;
            payment.PaymentStatus = paymentStatus;
            payment.Currency = currency;
            payment.PaymentMethod = paymentMethod;
            payment.PaymentMode = paymentMode;
            payment.FailureReason = failureReason;
            payment.TransactionRef = transactionRef;
            payment.TerminalRef = terminalRef;
            payment.TerminalId = terminalId;
            payment.TransactionId = transactionId;
            payment.PaymentChannel = paymentChannel;
            payment.OperatorCode = operatorCode;

            payment.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _paymentRepository.UpdateAsync(payment);
        }

    }
}