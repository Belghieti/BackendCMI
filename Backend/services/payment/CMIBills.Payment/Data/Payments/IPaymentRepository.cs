using CMIBills.Payment.Enums.Payments;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.Payment.Payments
{
    public partial interface IPaymentRepository : IRepository<Payment, Guid>
    {

        Task DeleteAllAsync(
            string? filterText = null,
            string? reference = null,
            string? externalRef = null,
            PaymentStatus? paymentStatus = null,
            decimal? totalAmountMin = null,
            decimal? totalAmountMax = null,
            string? currency = null,
            string? paymentMethod = null,
            string? paymentMode = null,
            string? failureReason = null,
            string? transactionRef = null,
            string? terminalRef = null,
            Guid? terminalId = null,
            Guid? transactionId = null,
            string? paymentChannel = null,
            string? operatorCode = null,
                    string? pdvCode = null,
            CancellationToken cancellationToken = default);
        Task<List<Payment>> GetListAsync(
                    string? filterText = null,
                    string? reference = null,
                    string? externalRef = null,
                    PaymentStatus? paymentStatus = null,
                    decimal? totalAmountMin = null,
                    decimal? totalAmountMax = null,
                    string? currency = null,
                    string? paymentMethod = null,
                    string? paymentMode = null,
                    string? failureReason = null,
                    string? transactionRef = null,
                    string? terminalRef = null,
                    Guid? terminalId = null,
                    Guid? transactionId = null,
                    string? paymentChannel = null,
                    string? operatorCode = null,
                    string? sorting = null,
                    int maxResultCount = int.MaxValue,
                    int skipCount = 0,
                    // Last on purpose: the Suite-generated PaymentsAppService calls this with
                    // POSITIONAL arguments ending at sorting/maxResultCount/skipCount, so a new
                    // parameter inserted before them silently rebinds that call. Appended, every
                    // existing caller keeps compiling untouched.
                    string? pdvCode = null,
                    CancellationToken cancellationToken = default
                );

        Task<long> GetCountAsync(
            string? filterText = null,
            string? reference = null,
            string? externalRef = null,
            PaymentStatus? paymentStatus = null,
            decimal? totalAmountMin = null,
            decimal? totalAmountMax = null,
            string? currency = null,
            string? paymentMethod = null,
            string? paymentMode = null,
            string? failureReason = null,
            string? transactionRef = null,
            string? terminalRef = null,
            Guid? terminalId = null,
            Guid? transactionId = null,
            string? paymentChannel = null,
            string? operatorCode = null,
                    string? pdvCode = null,
            CancellationToken cancellationToken = default);
    }
}