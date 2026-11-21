using ClosedXML.Excel;
using CMIBills.MerchantConfiguration.Services.Dtos.FileParses;
using CsvHelper;
using CsvHelper.Configuration;
using System.Formats.Asn1;
using System.Globalization;
using System.Linq;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.Services.FileParses
{
    public class FileParserService : ApplicationService, IFileParserService
    {
        public FileParseResult<T> ParseCsv<T>(
            TextReader reader,
            CsvConfiguration config = null) where T : class
        {
            var result = new FileParseResult<T>();
            config ??= new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                MissingFieldFound = null,
                HeaderValidated = null
            };

            try
            {
                using var csv = new CsvReader(reader, config);

                int rowNumber = 1;

                foreach (var record in csv.GetRecords<T>())
                {
                    rowNumber++;
                    result.TotalRows++;

                    try
                    {
                        var validationErrors = ValidateRecord(record, rowNumber);

                        if (validationErrors.Any())
                        {
                            result.Errors.AddRange(validationErrors);
                            result.InvalidRows++;
                        }
                        else
                        {
                            result.Data.Add(record);
                            result.ValidRows++;
                        }
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add(new FileParseError
                        {
                            RowNumber = rowNumber,
                            ErrorMessage = ExtractSafeMessage(ex)
                        });
                        result.InvalidRows++;
                    }
                }

                result.IsValid = !result.Errors.Any();
            }
            catch (Exception ex)
            {
                result.IsValid = false;
                result.Errors.Add(new FileParseError
                {
                    RowNumber = 0,
                    ErrorMessage = $"File parsing failed: {ExtractSafeMessage(ex)}"
                });
            }

            return result;
        }


        public FileParseResult<T> ParseExcel<T>(
            Stream fileStream,
            string sheetName = null) where T : class
        {
            var result = new FileParseResult<T>();

            try
            {
                using var workbook = new XLWorkbook(fileStream);
                var worksheet = string.IsNullOrWhiteSpace(sheetName)
                    ? workbook.Worksheet(1)
                    : workbook.Worksheet(sheetName);

                var headers = worksheet.Row(1).CellsUsed()
                    .Select(c => c.GetString())
                    .ToList();

                var properties = typeof(T).GetProperties();
                var rowNumber = 1;

                foreach (var row in worksheet.RowsUsed().Skip(1))
                {
                    rowNumber++;
                    result.TotalRows++;

                    try
                    {
                        var instance = Activator.CreateInstance<T>();
                        var hasError = false;

                        for (int i = 0; i < headers.Count; i++)
                        {
                            var header = headers[i];
                            var property = properties.FirstOrDefault(p =>
                                p.Name.Equals(header, StringComparison.OrdinalIgnoreCase));

                            if (property == null) continue;

                            var cellValue = row.Cell(i + 1).GetString();

                            try
                            {
                                var convertedValue = ConvertValue(cellValue, property.PropertyType);
                                property.SetValue(instance, convertedValue);
                            }
                            catch (Exception ex)
                            {
                                result.Errors.Add(new FileParseError
                                {
                                    RowNumber = rowNumber,
                                    FieldName = header,
                                    RawValue = cellValue,
                                    ErrorMessage = ExtractSafeMessage(ex)
                                });
                                hasError = true;
                            }
                        }

                        if (!hasError)
                        {
                            var validationErrors = ValidateRecord(instance, rowNumber);
                            if (validationErrors.Any())
                            {
                                result.Errors.AddRange(validationErrors);
                                result.InvalidRows++;
                            }
                            else
                            {
                                result.Data.Add(instance);
                                result.ValidRows++;
                            }
                        }
                        else
                        {
                            result.InvalidRows++;
                        }
                    }
                    catch (Exception ex)
                    {
                        result.Errors.Add(new FileParseError
                        {
                            RowNumber = rowNumber,
                            ErrorMessage = ExtractSafeMessage(ex)
                        });
                        result.InvalidRows++;
                    }
                }

                result.IsValid = result.ValidRows > 0 && result.Errors.Count == 0;
            }
            catch (Exception ex)
            {
                result.IsValid = false;
                result.Errors.Add(new FileParseError
                {
                    RowNumber = 0,
                    ErrorMessage = $"Excel parsing failed: {ExtractSafeMessage(ex)}"
                });
            }

            return result;
        }

        private List<FileParseError> ValidateRecord<T>(T record, int rowNumber)
        {
            var errors = new List<FileParseError>();
            var properties = typeof(T).GetProperties();

            foreach (var property in properties)
            {
                var value = property.GetValue(record);

                var requiredAttr = property.GetCustomAttributes(typeof(System.ComponentModel.DataAnnotations.RequiredAttribute), false).FirstOrDefault();
                if (requiredAttr != null && (value == null || string.IsNullOrWhiteSpace(value?.ToString())))
                {
                    errors.Add(new FileParseError
                    {
                        RowNumber = rowNumber,
                        FieldName = property.Name,
                        ErrorMessage = $"{property.Name} is required"
                    });
                }
            }

            return errors;
        }

        private object ConvertValue(string value, Type targetType)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;

            if (targetType == typeof(Guid) || targetType == typeof(Guid?))
            {
                return Guid.Parse(value);
            }

            if (targetType == typeof(int) || targetType == typeof(int?))
            {
                return int.Parse(value);
            }

            if (targetType == typeof(decimal) || targetType == typeof(decimal?))
            {
                return decimal.Parse(value);
            }

            if (targetType == typeof(DateTime) || targetType == typeof(DateTime?))
            {
                return DateTime.Parse(value);
            }

            if (targetType == typeof(bool) || targetType == typeof(bool?))
            {
                return bool.Parse(value);
            }

            return value;
        }

        /// <summary>
        /// Extracts ONLY the message string, nothing else - completely breaks exception chain
        /// </summary>
        private string ExtractSafeMessage(Exception ex)
        {
            return ex?.Message ?? "Unknown error";
        }

    }
}