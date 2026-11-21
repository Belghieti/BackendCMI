using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.FormLines
{
    public partial interface IFormLineRepository : IRepository<FormLine, int>
    {
        Task<List<FormLine>> GetListByFormIdAsync(
    Guid formId,
    string? sorting = null,
    int maxResultCount = int.MaxValue,
    int skipCount = 0,
    CancellationToken cancellationToken = default
);

        Task<long> GetCountByFormIdAsync(Guid formId, CancellationToken cancellationToken = default);

        Task<List<FormLine>> GetListAsync(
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
                    CancellationToken cancellationToken = default
                );

        Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default);
    }
}