using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.MerchantConfiguration.Forms
{
    public partial interface IFormRepository : IRepository<Form, Guid>
    {

        Task DeleteAllAsync(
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
            CancellationToken cancellationToken = default);
        Task<List<Form>> GetListAsync(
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
                    CancellationToken cancellationToken = default
                );

        Task<long> GetCountAsync(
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
            CancellationToken cancellationToken = default);
    }
}