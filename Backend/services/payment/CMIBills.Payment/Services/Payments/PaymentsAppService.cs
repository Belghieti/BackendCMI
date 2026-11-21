using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.Payment.Localization;
using CMIBills.Payment.Permissions;
using CMIBills.Payment.Payments;
using MiniExcelLibs;
using Volo.Abp.Content;
using Volo.Abp.Authorization;
using Volo.Abp.Caching;
using Microsoft.Extensions.Caching.Distributed;
using CMIBills.Payment.Shared;

namespace CMIBills.Payment.Payments
{

    [IgnoreAntiforgeryToken]
    public abstract class PaymentsAppServiceBase : ApplicationService
    {
        protected IDistributedCache<PaymentDownloadTokenCacheItem, string> _downloadTokenCache;
        protected IPaymentRepository _paymentRepository;
        protected PaymentManager _paymentManager;

        public PaymentsAppServiceBase(IPaymentRepository paymentRepository, PaymentManager paymentManager, IDistributedCache<PaymentDownloadTokenCacheItem, string> downloadTokenCache)
        {
            _downloadTokenCache = downloadTokenCache;
            _paymentRepository = paymentRepository;
            _paymentManager = paymentManager;

        }
        [Authorize(PaymentPermissions.Payments.Default)]
        public virtual async Task<PagedResultDto<PaymentDto>> GetListAsync(GetPaymentsInput input)
        {
            var totalCount = await _paymentRepository.GetCountAsync(input.FilterText, input.Reference, input.ExternalRef, input.PaymentStatus, input.TotalAmountMin, input.TotalAmountMax, input.Currency, input.PaymentMethod, input.PaymentMode, input.FailureReason, input.TransactionRef, input.TerminalRef, input.TerminalId, input.TransactionId, input.PaymentChannel, input.OperatorCode);
            var items = await _paymentRepository.GetListAsync(input.FilterText, input.Reference, input.ExternalRef, input.PaymentStatus, input.TotalAmountMin, input.TotalAmountMax, input.Currency, input.PaymentMethod, input.PaymentMode, input.FailureReason, input.TransactionRef, input.TerminalRef, input.TerminalId, input.TransactionId, input.PaymentChannel, input.OperatorCode, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<PaymentDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<Payment>, List<PaymentDto>>(items)
            };
        }
        [Authorize(PaymentPermissions.Payments.Default)]
        public virtual async Task<PaymentDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<Payment, PaymentDto>(await _paymentRepository.GetAsync(id));
        }

        [Authorize(PaymentPermissions.Payments.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _paymentRepository.DeleteAsync(id);
        }

        // F-39: the generic CRUD create is a mass-assignment vector — a caller with Payments.Create could
        // set PaymentStatus/TotalAmount directly and forge a "successful" payment. The real lifecycle is
        // initiate/complete (which builds the entity directly with validated amounts), so this generic
        // create is removed from the HTTP API. In-process/DI callers are unaffected by RemoteService(false).
        [RemoteService(false)]
        [Authorize(PaymentPermissions.Payments.Create)]
        public virtual async Task<PaymentDto> CreateAsync(PaymentCreateDto input)
        {

            var payment = await _paymentManager.CreateAsync(
            input.Reference, input.TotalAmount, input.ExternalRef, input.PaymentStatus, input.Currency, input.PaymentMethod, input.PaymentMode, input.FailureReason, input.TransactionRef, input.TerminalRef, input.TerminalId, input.TransactionId, input.PaymentChannel, input.OperatorCode
            );

            return ObjectMapper.Map<Payment, PaymentDto>(payment);
        }

        // F-39: generic CRUD update also lets a caller overwrite PaymentStatus/TotalAmount on an existing
        // payment — removed from the HTTP API (status transitions belong to the payment-processing flow).
        [RemoteService(false)]
        [Authorize(PaymentPermissions.Payments.Edit)]
        public virtual async Task<PaymentDto> UpdateAsync(Guid id, PaymentUpdateDto input)
        {

            var payment = await _paymentManager.UpdateAsync(
            id,
            input.Reference, input.TotalAmount, input.ExternalRef, input.PaymentStatus, input.Currency, input.PaymentMethod, input.PaymentMode, input.FailureReason, input.TransactionRef, input.TerminalRef, input.TerminalId, input.TransactionId, input.PaymentChannel, input.OperatorCode, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<Payment, PaymentDto>(payment);
        }

        [AllowAnonymous]
        public virtual async Task<IRemoteStreamContent> GetListAsExcelFileAsync(PaymentExcelDownloadDto input)
        {
            var downloadToken = await _downloadTokenCache.GetAsync(input.DownloadToken);
            if (downloadToken == null || input.DownloadToken != downloadToken.Token)
            {
                throw new AbpAuthorizationException("Invalid download token: " + input.DownloadToken);
            }

            var items = await _paymentRepository.GetListAsync(input.FilterText, input.Reference, input.ExternalRef, input.PaymentStatus, input.TotalAmountMin, input.TotalAmountMax, input.Currency, input.PaymentMethod, input.PaymentMode, input.FailureReason, input.TransactionRef, input.TerminalRef, input.TerminalId, input.TransactionId, input.PaymentChannel, input.OperatorCode);

            var memoryStream = new MemoryStream();
            await memoryStream.SaveAsAsync(ObjectMapper.Map<List<Payment>, List<PaymentExcelDto>>(items));
            memoryStream.Seek(0, SeekOrigin.Begin);

            return new RemoteStreamContent(memoryStream, "Payments.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        }

        [Authorize(PaymentPermissions.Payments.Delete)]
        public virtual async Task DeleteByIdsAsync(List<Guid> paymentIds)
        {
            await _paymentRepository.DeleteManyAsync(paymentIds);
        }

        [Authorize(PaymentPermissions.Payments.Delete)]
        public virtual async Task DeleteAllAsync(GetPaymentsInput input)
        {
            await _paymentRepository.DeleteAllAsync(input.FilterText, input.Reference, input.ExternalRef, input.PaymentStatus, input.TotalAmountMin, input.TotalAmountMax, input.Currency, input.PaymentMethod, input.PaymentMode, input.FailureReason, input.TransactionRef, input.TerminalRef, input.TerminalId, input.TransactionId, input.PaymentChannel, input.OperatorCode);
        }
        [Authorize(PaymentPermissions.Payments.Default)]
        public virtual async Task<CMIBills.Payment.Shared.DownloadTokenResultDto> GetDownloadTokenAsync()
        {
            var token = Guid.NewGuid().ToString("N");

            await _downloadTokenCache.SetAsync(
                token,
                new PaymentDownloadTokenCacheItem { Token = token },
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
                });

            return new CMIBills.Payment.Shared.DownloadTokenResultDto
            {
                Token = token
            };
        }
    }
}