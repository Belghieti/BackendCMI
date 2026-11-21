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

namespace CMIBills.MerchantConfiguration.FormLines
{
    public abstract class EfCoreFormLineRepositoryBase : EfCoreRepository<MerchantConfigurationDbContext, FormLine, int>
    {
        public EfCoreFormLineRepositoryBase(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {

        }

        public virtual async Task<List<FormLine>> GetListByFormIdAsync(
           Guid formId,
           string? sorting = null,
           int maxResultCount = int.MaxValue,
           int skipCount = 0,
           CancellationToken cancellationToken = default)
        {
            var query = (await GetQueryableAsync()).Where(x => x.FormId == formId);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? FormLineConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountByFormIdAsync(Guid formId, CancellationToken cancellationToken = default)
        {
            return await (await GetQueryableAsync()).Where(x => x.FormId == formId).CountAsync(cancellationToken);
        }

        public virtual async Task<List<FormLine>> GetListAsync(
            string? filterText = null,
            string? label = null,
            string? name = null,
            FieldType? fieldType = null,
            bool? isRequired = null,
            string? placeholder = null,
            int? orderMin = null,
            int? orderMax = null,
            string? defaultValue = null,
            string? helpText = null,
            bool? isVisible = null,
            bool? isActive = null,
            string? icon = null,
            bool? isReadOnly = null,
            int? maxLengthMin = null,
            int? maxLengthMax = null,
            int? minLengthMin = null,
            int? minLengthMax = null,
            decimal? maxValueMin = null,
            decimal? maxValueMax = null,
            decimal? minValueMin = null,
            decimal? minValueMax = null,
            decimal? stepMin = null,
            decimal? stepMax = null,
            string? regex = null,
            string? optionsJson = null,
            string? optionsUrl = null,
            StorageType? storageType = null,
            string? systemKey = null,
            bool? isInfoToShow = null,
            string? sorting = null,
            int maxResultCount = int.MaxValue,
            int skipCount = 0,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetQueryableAsync()), filterText, label, name, fieldType, isRequired, placeholder, orderMin, orderMax, defaultValue, helpText, isVisible, isActive, icon, isReadOnly, maxLengthMin, maxLengthMax, minLengthMin, minLengthMax, maxValueMin, maxValueMax, minValueMin, minValueMax, stepMin, stepMax, regex, optionsJson, optionsUrl, storageType, systemKey, isInfoToShow);
            query = query.OrderBy(string.IsNullOrWhiteSpace(sorting) ? FormLineConsts.GetDefaultSorting(false) : sorting);
            return await query.PageBy(skipCount, maxResultCount).ToListAsync(cancellationToken);
        }

        public virtual async Task<long> GetCountAsync(
            string? filterText = null,
            string? label = null,
            string? name = null,
            FieldType? fieldType = null,
            bool? isRequired = null,
            string? placeholder = null,
            int? orderMin = null,
            int? orderMax = null,
            string? defaultValue = null,
            string? helpText = null,
            bool? isVisible = null,
            bool? isActive = null,
            string? icon = null,
            bool? isReadOnly = null,
            int? maxLengthMin = null,
            int? maxLengthMax = null,
            int? minLengthMin = null,
            int? minLengthMax = null,
            decimal? maxValueMin = null,
            decimal? maxValueMax = null,
            decimal? minValueMin = null,
            decimal? minValueMax = null,
            decimal? stepMin = null,
            decimal? stepMax = null,
            string? regex = null,
            string? optionsJson = null,
            string? optionsUrl = null,
            StorageType? storageType = null,
            string? systemKey = null,
            bool? isInfoToShow = null,
            CancellationToken cancellationToken = default)
        {
            var query = ApplyFilter((await GetDbSetAsync()), filterText, label, name, fieldType, isRequired, placeholder, orderMin, orderMax, defaultValue, helpText, isVisible, isActive, icon, isReadOnly, maxLengthMin, maxLengthMax, minLengthMin, minLengthMax, maxValueMin, maxValueMax, minValueMin, minValueMax, stepMin, stepMax, regex, optionsJson, optionsUrl, storageType, systemKey, isInfoToShow);
            return await query.LongCountAsync(GetCancellationToken(cancellationToken));
        }

        protected virtual IQueryable<FormLine> ApplyFilter(
            IQueryable<FormLine> query,
            string? filterText = null,
            string? label = null,
            string? name = null,
            FieldType? fieldType = null,
            bool? isRequired = null,
            string? placeholder = null,
            int? orderMin = null,
            int? orderMax = null,
            string? defaultValue = null,
            string? helpText = null,
            bool? isVisible = null,
            bool? isActive = null,
            string? icon = null,
            bool? isReadOnly = null,
            int? maxLengthMin = null,
            int? maxLengthMax = null,
            int? minLengthMin = null,
            int? minLengthMax = null,
            decimal? maxValueMin = null,
            decimal? maxValueMax = null,
            decimal? minValueMin = null,
            decimal? minValueMax = null,
            decimal? stepMin = null,
            decimal? stepMax = null,
            string? regex = null,
            string? optionsJson = null,
            string? optionsUrl = null,
            StorageType? storageType = null,
            string? systemKey = null,
            bool? isInfoToShow = null)
        {
            return query
                    .WhereIf(!string.IsNullOrWhiteSpace(filterText), e => e.Label!.Contains(filterText!) || e.Name!.Contains(filterText!) || e.Placeholder!.Contains(filterText!) || e.DefaultValue!.Contains(filterText!) || e.HelpText!.Contains(filterText!) || e.Icon!.Contains(filterText!) || e.Regex!.Contains(filterText!) || e.OptionsJson!.Contains(filterText!) || e.OptionsUrl!.Contains(filterText!) || e.SystemKey!.Contains(filterText!))
                    .WhereIf(!string.IsNullOrWhiteSpace(label), e => e.Label.Contains(label))
                    .WhereIf(!string.IsNullOrWhiteSpace(name), e => e.Name.Contains(name))
                    .WhereIf(fieldType.HasValue, e => e.FieldType == fieldType)
                    .WhereIf(isRequired.HasValue, e => e.IsRequired == isRequired)
                    .WhereIf(!string.IsNullOrWhiteSpace(placeholder), e => e.Placeholder.Contains(placeholder))
                    .WhereIf(orderMin.HasValue, e => e.Order >= orderMin!.Value)
                    .WhereIf(orderMax.HasValue, e => e.Order <= orderMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(defaultValue), e => e.DefaultValue.Contains(defaultValue))
                    .WhereIf(!string.IsNullOrWhiteSpace(helpText), e => e.HelpText.Contains(helpText))
                    .WhereIf(isVisible.HasValue, e => e.IsVisible == isVisible)
                    .WhereIf(isActive.HasValue, e => e.IsActive == isActive)
                    .WhereIf(!string.IsNullOrWhiteSpace(icon), e => e.Icon.Contains(icon))
                    .WhereIf(isReadOnly.HasValue, e => e.IsReadOnly == isReadOnly)
                    .WhereIf(maxLengthMin.HasValue, e => e.MaxLength >= maxLengthMin!.Value)
                    .WhereIf(maxLengthMax.HasValue, e => e.MaxLength <= maxLengthMax!.Value)
                    .WhereIf(minLengthMin.HasValue, e => e.MinLength >= minLengthMin!.Value)
                    .WhereIf(minLengthMax.HasValue, e => e.MinLength <= minLengthMax!.Value)
                    .WhereIf(maxValueMin.HasValue, e => e.MaxValue >= maxValueMin!.Value)
                    .WhereIf(maxValueMax.HasValue, e => e.MaxValue <= maxValueMax!.Value)
                    .WhereIf(minValueMin.HasValue, e => e.MinValue >= minValueMin!.Value)
                    .WhereIf(minValueMax.HasValue, e => e.MinValue <= minValueMax!.Value)
                    .WhereIf(stepMin.HasValue, e => e.Step >= stepMin!.Value)
                    .WhereIf(stepMax.HasValue, e => e.Step <= stepMax!.Value)
                    .WhereIf(!string.IsNullOrWhiteSpace(regex), e => e.Regex.Contains(regex))
                    .WhereIf(!string.IsNullOrWhiteSpace(optionsJson), e => e.OptionsJson.Contains(optionsJson))
                    .WhereIf(!string.IsNullOrWhiteSpace(optionsUrl), e => e.OptionsUrl.Contains(optionsUrl))
                    .WhereIf(storageType.HasValue, e => e.StorageType == storageType)
                    .WhereIf(!string.IsNullOrWhiteSpace(systemKey), e => e.SystemKey.Contains(systemKey))
                    .WhereIf(isInfoToShow.HasValue, e => e.IsInfoToShow == isInfoToShow);
        }
    }
}