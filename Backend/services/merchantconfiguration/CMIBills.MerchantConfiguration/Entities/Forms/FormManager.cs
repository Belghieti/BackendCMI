using CMIBills.MerchantConfiguration.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using JetBrains.Annotations;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.Data;

namespace CMIBills.MerchantConfiguration.Forms
{
    public abstract class FormManagerBase : DomainService
    {
        protected IFormRepository _formRepository;

        public FormManagerBase(IFormRepository formRepository)
        {
            _formRepository = formRepository;
        }

        public virtual async Task<Form> CreateAsync(
        string name, string code, int version, bool isActive, bool showProgressBar, string? title = null, string? description = null, Guid? billId = null, FormType? formType = null, Layout? layout = null, string? submitButtonText = null, string? cancelButtonText = null, string? submissionLimit = null)
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.NotNullOrWhiteSpace(code, nameof(code));

            var form = new Form(
             GuidGenerator.Create(),
             name, code, version, isActive, showProgressBar, title, description, billId, formType, layout, submitButtonText, cancelButtonText, submissionLimit
             );

            return await _formRepository.InsertAsync(form);
        }

        public virtual async Task<Form> UpdateAsync(
            Guid id,
            string name, string code, int version, bool isActive, bool showProgressBar, string? title = null, string? description = null, Guid? billId = null, FormType? formType = null, Layout? layout = null, string? submitButtonText = null, string? cancelButtonText = null, string? submissionLimit = null, [CanBeNull] string? concurrencyStamp = null
        )
        {
            Check.NotNullOrWhiteSpace(name, nameof(name));
            Check.NotNullOrWhiteSpace(code, nameof(code));

            var form = await _formRepository.GetAsync(id);

            form.Name = name;
            form.Code = code;
            form.Version = version;
            form.IsActive = isActive;
            form.ShowProgressBar = showProgressBar;
            form.Title = title;
            form.Description = description;
            form.BillId = billId;
            form.FormType = formType;
            form.Layout = layout;
            form.SubmitButtonText = submitButtonText;
            form.CancelButtonText = cancelButtonText;
            form.SubmissionLimit = submissionLimit;

            form.SetConcurrencyStampIfNotNull(concurrencyStamp);
            return await _formRepository.UpdateAsync(form);
        }

    }
}