using CMIBills.Payment.Services.Dtos.Grpc.Form;
using CMIBills.Payment.Services.Dtos.HttpCommunications.FatouratiAggregator;
using CMIBills.Payment.Services.Dtos.Payments;
using System.Text.RegularExpressions;

namespace CMIBills.Payment.Validations
{
    public static class FormValidation
    {
        /// <summary>
        /// Validates the form data against form line rules
        /// </summary>
        public static List<string> ValidateForm(DeclarePaymentRequest request, FormCompleteInfo form)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (form == null) throw new ArgumentNullException(nameof(form));

            var errors = new List<string>();

            foreach (var formLine in form.FormLines.Where(fl => fl.IsActive))
            {
                var formValue = request.FormValues?.FirstOrDefault(fv => fv.Name == formLine.Name);
                var value = formValue?.Value;

                // Required field validation
                if (formLine.IsRequired && string.IsNullOrWhiteSpace(value))
                {
                    errors.Add($"Field '{formLine.Label}' is required.");
                    continue; // Skip other validations if value is missing
                }

                // Skip validations if field is not required and value is empty
                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                // Length validations
                if (formLine.MinLength > 0 && value.Length < formLine.MinLength)
                {
                    errors.Add($"Field '{formLine.Label}' must be at least {formLine.MinLength} characters long.");
                }

                if (formLine.MaxLength > 0 && value.Length > formLine.MaxLength)
                {
                    errors.Add($"Field '{formLine.Label}' must not exceed {formLine.MaxLength} characters.");
                }

                // Numeric range validations
                if (formLine.MinValue > 0 || formLine.MaxValue > 0)
                {
                    if (decimal.TryParse(value, out var numericValue))
                    {
                        if (formLine.MinValue > 0 && numericValue < formLine.MinValue)
                        {
                            errors.Add($"Field '{formLine.Label}' must be at least {formLine.MinValue}.");
                        }

                        if (formLine.MaxValue > 0 && numericValue > formLine.MaxValue)
                        {
                            errors.Add($"Field '{formLine.Label}' must not exceed {formLine.MaxValue}.");
                        }
                    }
                    else
                    {
                        errors.Add($"Field '{formLine.Label}' must be a valid number.");
                    }
                }

                // Regex validation
                if (!string.IsNullOrWhiteSpace(formLine.Regex))
                {
                    try
                    {
                        if (!Regex.IsMatch(value, formLine.Regex))
                        {
                            errors.Add($"Field '{formLine.Label}' format is invalid.");
                        }
                    }
                    catch (Exception)
                    {
                        errors.Add($"Field '{formLine.Label}' has an invalid validation pattern.");
                    }
                }
            }

            return errors;
        }

        /// <summary>
        /// Gets system key values from form data
        /// </summary>
        public static Dictionary<string, string?> GetSystemKeyValues(
            DeclarePaymentRequest request,
            FormCompleteInfo form,
            List<SystemKeyInfo> systemKeys)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (form == null) throw new ArgumentNullException(nameof(form));
            if (systemKeys == null) throw new ArgumentNullException(nameof(systemKeys));

            var result = new Dictionary<string, string?>();

            foreach (var systemKey in systemKeys)
            {
                // Find form line that has this system key
                var formLine = form.FormLines.FirstOrDefault(fl =>
                    fl.IsActive &&
                    !string.IsNullOrWhiteSpace(fl.SystemKey) &&
                    fl.SystemKey.Equals(systemKey.Key, StringComparison.OrdinalIgnoreCase));

                if (formLine == null)
                {
                    // No form line exists for this system key
                    result[systemKey.Key] = null;
                    continue;
                }

                // Try to get the form value by Name
                var formValue = request.FormValues?.FirstOrDefault(fv => fv.Name == formLine.Name);
                var value = formValue?.Value;

                // Use form value if exists and not empty, otherwise use default value
                result[systemKey.Key] = !string.IsNullOrWhiteSpace(value)
                    ? value
                    : formLine.DefaultValue;
            }

            return result;
        }

        /// <summary>
        /// Gets info to show (fields marked as IsInfoToShow)
        /// </summary>
        public static List<ExtraDataDto> GetInfoToShow(DeclarePaymentRequest request, FormCompleteInfo form)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (form == null) throw new ArgumentNullException(nameof(form));

            var result = new List<ExtraDataDto>();

            var infoFields = form.FormLines.Where(fl => fl.IsActive && fl.IsInfoToShow);

            foreach (var formLine in infoFields)
            {
                // Get form value by Name
                var formValue = request.FormValues?.FirstOrDefault(fv => fv.Name == formLine.Name);
                var value = formValue?.Value;

                // Use form value if exists and not empty, otherwise use default value
                var resolvedValue = !string.IsNullOrWhiteSpace(value)
                    ? value
                    : formLine.DefaultValue;

                result.Add(new ExtraDataDto
                {
                    Key = formLine.Label,
                    Value = resolvedValue ?? string.Empty
                });
            }

            return result;
        }

        /// <summary>
        /// Gets extra data (fields without system key and not marked as info to show)
        /// </summary>
        public static List<ExtraDataDto> GetExtraData(DeclarePaymentRequest request, FormCompleteInfo form)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (form == null) throw new ArgumentNullException(nameof(form));

            var result = new List<ExtraDataDto>();

            var extraFields = form.FormLines.Where(fl =>
                fl.IsActive &&
                string.IsNullOrWhiteSpace(fl.SystemKey) &&
                !fl.IsInfoToShow);

            foreach (var formLine in extraFields)
            {
                // Get form value by Name
                var formValue = request.FormValues?.FirstOrDefault(fv => fv.Name == formLine.Name);
                var value = formValue?.Value;

                // Use form value if exists and not empty, otherwise use default value
                var resolvedValue = !string.IsNullOrWhiteSpace(value)
                    ? value
                    : formLine.DefaultValue;

                result.Add(new ExtraDataDto
                {
                    Key = formLine.Name,
                    Value = resolvedValue ?? string.Empty
                });
            }

            return result;
        }

        /// <summary>
        /// Helper to get a specific system key value
        /// </summary>
        public static string? GetSystemKeyValue(
            DeclarePaymentRequest request,
            FormCompleteInfo form,
            string systemKey)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (form == null) throw new ArgumentNullException(nameof(form));
            if (string.IsNullOrWhiteSpace(systemKey)) throw new ArgumentException("System key cannot be empty", nameof(systemKey));

            var formLine = form.FormLines.FirstOrDefault(fl =>
                fl.IsActive &&
                !string.IsNullOrWhiteSpace(fl.SystemKey) &&
                fl.SystemKey.Equals(systemKey, StringComparison.OrdinalIgnoreCase));

            if (formLine == null)
            {
                return null;
            }

            var formValue = request.FormValues?.FirstOrDefault(fv => fv.Name == formLine.Name);
            var value = formValue?.Value;

            return !string.IsNullOrWhiteSpace(value) ? value : formLine.DefaultValue;
        }
    }
}
