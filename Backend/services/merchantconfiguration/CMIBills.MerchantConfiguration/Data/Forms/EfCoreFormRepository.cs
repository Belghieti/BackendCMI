using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.MerchantConfiguration.Data;

namespace CMIBills.MerchantConfiguration.Forms
{
    public abstract class EfCoreFormRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, Form, Guid>
    {
        public EfCoreFormRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task DeleteAllAsync(
            string? filterText = null,
                        string? name = null,
            string? code = null,
            string? title = null,
            string? description = null,
            Guid? billId = null,
            FormType? formType = null,
            int? versionMin = null,
            int? versionMax = null,
            bool? isActive = null,
            Layout? layout = null,
            string? submitButtonText = null,
            string? cancelButtonText = null,
            bool? showProgressBar = null,
            string? submissionLimit = null,
            CancellationToken cancellationToken = default)
        {

            var query = await GetQueryableAsync();

            query = ApplyFilter(query, filterText, name, code, title, description, billId, formType, versionMin, versionMax, isActive, layout, submitButtonText, cancelButtonText, showProgressBar, submissionLimit);

            var ids = query.Select(x => x.Id);
            await DeleteManyAsync(ids, cancellationToken: GetCancellationToken(cancellationToken));
        }

        public virtual async Task<List<Form>> GetListAsync(
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? title = null,
            string? description = null,
            Guid? billId = null,
            FormType? formType = null,
            int? versionMin = null,
            int? versionMax = null,
            bool? isActive = null,
            Layout? layout = null,
            string? submitButtonText = null,
            string? cancelButtonText = null,
            bool? showProgressBar = null,
            string? submissionLimit = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, name, code, title, description, billId, formType, versionMin, versionMax, isActive, layout, submitButtonText, cancelButtonText, showProgressBar, submissionLimit);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? FormConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? title = null,
            string? description = null,
            Guid? billId = null,
            FormType? formType = null,
            int? versionMin = null,
            int? versionMax = null,
            bool? isActive = null,
            Layout? layout = null,
            string? submitButtonText = null,
            string? cancelButtonText = null,
            bool? showProgressBar = null,
            string? submissionLimit = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, name, code, title, description, billId, formType, versionMin, versionMax, isActive, layout, submitButtonText, cancelButtonText, showProgressBar, submissionLimit);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<Form> ApplyFilter(
            IQueryable<Form> query,
            string? filterText = null,
            string? name = null,
            string? code = null,
            string? title = null,
            string? description = null,
            Guid? billId = null,
            FormType? formType = null,
            int? versionMin = null,
            int? versionMax = null,
            bool? isActive = null,
            Layout? layout = null,
            string? submitButtonText = null,
            string? cancelButtonText = null,
            bool? showProgressBar = null,
            string? submissionLimit = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Name!.Contains(filterText!) || e.Code!.Contains(filterText!) || e.Title!.Contains(filterText!) || e.Description!.Contains(filterText!) || e.SubmitButtonText!.Contains(filterText!) || e.CancelButtonText!.Contains(filterText!) || e.SubmissionLimit!.Contains(filterText!))
                    .WhereIf(!string.IsNullOrWhiteSpace(name), e => e.Name.Contains(name))
                    .WhereIf(!string.IsNullOrWhiteSpace(code), e => e.Code.Contains(code))
                    .WhereIf(!string.IsNullOrWhiteSpace(title), e => e.Title.Contains(title))
                    .WhereIf(!string.IsNullOrWhiteSpace(description), e => e.Description.Contains(description))
                    .WhereIf(billId.HasValue, e => e.BillId == billId)
                    .WhereIf(formType.HasValue, e => e.FormType == formType)
                    .WhereIf(versionMin.HasValue, e => e.Version >= versionMin!.Value)
                    .WhereIf(versionMax.HasValue, e => e.Version <= versionMax!.Value)
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive)
                    .WhereIf(layout.HasValue, e => e.Layout == layout)
                    .WhereIf(!string.IsNullOrWhiteSpace(submitButtonText), e => e.SubmitButtonText.Contains(submitButtonText))
                    .WhereIf(!string.IsNullOrWhiteSpace(cancelButtonText), e => e.CancelButtonText.Contains(cancelButtonText))
                    .WhereIf(showProgressBar.HasValue, e => e.ShowProgressBar == showProgressBar)
                    .WhereIf(!string.IsNullOrWhiteSpace(submissionLimit), e => e.SubmissionLimit.Contains(submissionLimit));
        }
    }
}