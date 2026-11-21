using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.Payment.Permissions;
using CMIBills.Payment.Refunds;
using MiniExcelLibs;
using Volo.Abp.Content;
using Volo.Abp.Authorization;
using Volo.Abp.Caching;
using Microsoft.Extensions.Caching.Distributed;
using CMIBills.Payment.Shared;

namespace CMIBills.Payment.Refunds
{

    public abstract class RefundsAppServiceBase : ApplicationService
    {
        protected IDistributedCache<RefundDownloadTokenCacheItem, string> _downloadTokenCache;
        protected IRefundRepository _refundRepository;
        protected RefundManager _refundManager;

        public RefundsAppServiceBase(IRefundRepository refundRepository, RefundManager refundManager, IDistributedCache<RefundDownloadTokenCacheItem, string> downloadTokenCache)
        {
            _downloadTokenCache = downloadTokenCache;
            _refundRepository = refundRepository;
            _refundManager = refundManager;

        }

        [Authorize(PaymentPermissions.Refunds.Default)]
        public virtual async Task<PagedResultDto<RefundDto>> GetListAsync(GetRefundsInput input)
        {
            var totalCount = await _refundRepository.GetCountAsync(input.FilterText, input.RefundReference, input.FatouratiTransactionRef, input.PaymentRef, input.PaymentSystemTransactionRef, input.OrderId, input.ChannelCode, input.OperatorCode, input.SourceId, input.TokenRef, input.RefundedAmountMin, input.RefundedAmountMax, input.Currency, input.Status, input.TransactionDateMin, input.TransactionDateMax, input.IsIntegrityVerified, input.RefundSplit, input.Metadata);
            var items = await _refundRepository.GetListAsync(input.FilterText, input.RefundReference, input.FatouratiTransactionRef, input.PaymentRef, input.PaymentSystemTransactionRef, input.OrderId, input.ChannelCode, input.OperatorCode, input.SourceId, input.TokenRef, input.RefundedAmountMin, input.RefundedAmountMax, input.Currency, input.Status, input.TransactionDateMin, input.TransactionDateMax, input.IsIntegrityVerified, input.RefundSplit, input.Metadata, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<RefundDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<Refund>, List<RefundDto>>(items)
            };
        }

        [Authorize(PaymentPermissions.Refunds.Default)]
        public virtual async Task<RefundDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<Refund, RefundDto>(await _refundRepository.GetAsync(id));
        }

        [Authorize(PaymentPermissions.Refunds.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _refundRepository.DeleteAsync(id);
        }

        // F-43: generic CRUD create is a mass-assignment vector — a caller could set Status /
        // IsIntegrityVerified / RefundedAmount and forge a verified refund. The real flow is
        // ProcessRefundNotification (builds the entity directly), so this is removed from the HTTP API.
        [RemoteService(false)]
        [Authorize(PaymentPermissions.Refunds.Create)]
        public virtual async Task<RefundDto> CreateAsync(RefundCreateDto input)
        {

            var refund = await _refundManager.CreateAsync(
            input.RefundReference, input.FatouratiTransactionRef, input.PaymentRef, input.RefundedAmount, input.Status, input.TransactionDate, input.IsIntegrityVerified, input.PaymentSystemTransactionRef, input.OrderId, input.ChannelCode, input.OperatorCode, input.SourceId, input.TokenRef, input.Currency, input.RefundSplit, input.Metadata
            );

            return ObjectMapper.Map<Refund, RefundDto>(refund);
        }

        // F-43: generic CRUD update likewise lets a caller overwrite Status/IsIntegrityVerified/amount —
        // removed from the HTTP API.
        [RemoteService(false)]
        [Authorize(PaymentPermissions.Refunds.Edit)]
        public virtual async Task<RefundDto> UpdateAsync(Guid id, RefundUpdateDto input)
        {

            var refund = await _refundManager.UpdateAsync(
            id,
            input.RefundReference, input.FatouratiTransactionRef, input.PaymentRef, input.RefundedAmount, input.Status, input.TransactionDate, input.IsIntegrityVerified, input.PaymentSystemTransactionRef, input.OrderId, input.ChannelCode, input.OperatorCode, input.SourceId, input.TokenRef, input.Currency, input.RefundSplit, input.Metadata, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<Refund, RefundDto>(refund);
        }

        [AllowAnonymous]
        public virtual async Task<IRemoteStreamContent> GetListAsExcelFileAsync(RefundExcelDownloadDto input)
        {
            var downloadToken = await _downloadTokenCache.GetAsync(input.DownloadToken);
            if (downloadToken == null || input.DownloadToken != downloadToken.Token)
            {
                throw new AbpAuthorizationException("Invalid download token: " + input.DownloadToken);
            }

            var items = await _refundRepository.GetListAsync(input.FilterText, input.RefundReference, input.FatouratiTransactionRef, input.PaymentRef, input.PaymentSystemTransactionRef, input.OrderId, input.ChannelCode, input.OperatorCode, input.SourceId, input.TokenRef, input.RefundedAmountMin, input.RefundedAmountMax, input.Currency, input.Status, input.TransactionDateMin, input.TransactionDateMax, input.IsIntegrityVerified, input.RefundSplit, input.Metadata);

            var memoryStream = new MemoryStream();
            await memoryStream.SaveAsAsync(ObjectMapper.Map<List<Refund>, List<RefundExcelDto>>(items));
            memoryStream.Seek(0, SeekOrigin.Begin);

            return new RemoteStreamContent(memoryStream, "Refunds.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
        }

        [Authorize(PaymentPermissions.Refunds.Delete)]
        public virtual async Task DeleteByIdsAsync(List<Guid> refundIds)
        {
            await _refundRepository.DeleteManyAsync(refundIds);
        }

        [Authorize(PaymentPermissions.Refunds.Delete)]
        public virtual async Task DeleteAllAsync(GetRefundsInput input)
        {
            await _refundRepository.DeleteAllAsync(input.FilterText, input.RefundReference, input.FatouratiTransactionRef, input.PaymentRef, input.PaymentSystemTransactionRef, input.OrderId, input.ChannelCode, input.OperatorCode, input.SourceId, input.TokenRef, input.RefundedAmountMin, input.RefundedAmountMax, input.Currency, input.Status, input.TransactionDateMin, input.TransactionDateMax, input.IsIntegrityVerified, input.RefundSplit, input.Metadata);
        }

        [Authorize(PaymentPermissions.Refunds.Default)]
        public virtual async Task<CMIBills.Payment.Shared.DownloadTokenResultDto> GetDownloadTokenAsync()
        {
            var token = Guid.NewGuid().ToString("N");

            await _downloadTokenCache.SetAsync(
                token,
                new RefundDownloadTokenCacheItem { Token = token },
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