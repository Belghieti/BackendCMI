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
using CMIBills.Payment.Receipts;

namespace CMIBills.Payment.Receipts
{

    [Authorize(PaymentPermissions.Receipts.Default)]
    public abstract class ReceiptsAppServiceBase : ApplicationService
    {

        protected IReceiptRepository _receiptRepository;
        protected ReceiptManager _receiptManager;

        public ReceiptsAppServiceBase(IReceiptRepository receiptRepository, ReceiptManager receiptManager)
        {

            _receiptRepository = receiptRepository;
            _receiptManager = receiptManager;

        }

        public virtual async Task<PagedResultDto<ReceiptDto>> GetListAsync(GetReceiptsInput input)
        {
            var totalCount = await _receiptRepository.GetCountAsync(input.FilterText, input.TransactionId, input.ReceiptNumber, input.Template, input.Data, input.Format, input.PrintedAtMin, input.PrintedAtMax, input.ReprintedAtMin, input.ReprintedAtMax, input.IsPrinted, input.ReprintCountMin, input.ReprintCountMax, input.QrCode, input.DigitalCopy, input.EmailSent, input.SmsSent);
            var items = await _receiptRepository.GetListAsync(input.FilterText, input.TransactionId, input.ReceiptNumber, input.Template, input.Data, input.Format, input.PrintedAtMin, input.PrintedAtMax, input.ReprintedAtMin, input.ReprintedAtMax, input.IsPrinted, input.ReprintCountMin, input.ReprintCountMax, input.QrCode, input.DigitalCopy, input.EmailSent, input.SmsSent, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<ReceiptDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<Receipt>, List<ReceiptDto>>(items)
            };
        }

        public virtual async Task<ReceiptDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<Receipt, ReceiptDto>(await _receiptRepository.GetAsync(id));
        }

        [Authorize(PaymentPermissions.Receipts.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _receiptRepository.DeleteAsync(id);
        }

        [Authorize(PaymentPermissions.Receipts.Create)]
        public virtual async Task<ReceiptDto> CreateAsync(ReceiptCreateDto input)
        {

            var receipt = await _receiptManager.CreateAsync(
            input.TransactionId, input.ReceiptNumber, input.Template, input.Data, input.Format, input.PrintedAt, input.ReprintedAt, input.IsPrinted, input.ReprintCount, input.QrCode, input.EmailSent, input.SmsSent, input.DigitalCopy
            );

            return ObjectMapper.Map<Receipt, ReceiptDto>(receipt);
        }

        [Authorize(PaymentPermissions.Receipts.Edit)]
        public virtual async Task<ReceiptDto> UpdateAsync(Guid id, ReceiptUpdateDto input)
        {

            var receipt = await _receiptManager.UpdateAsync(
            id,
            input.TransactionId, input.ReceiptNumber, input.Template, input.Data, input.Format, input.PrintedAt, input.ReprintedAt, input.IsPrinted, input.ReprintCount, input.QrCode, input.EmailSent, input.SmsSent, input.DigitalCopy
            );

            return ObjectMapper.Map<Receipt, ReceiptDto>(receipt);
        }
    }
}