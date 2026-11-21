using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Terminals;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.DependencyInjection;
using ClosedXML.Excel;

namespace CMIBills.Web.Services.ExcelExport
{
    public class TerminalImportService : ApplicationService, ITransientDependency
    {
        private readonly ITerminalsAppService _terminalsAppService;

        public TerminalImportService(ITerminalsAppService terminalsAppService)
        {
            _terminalsAppService = terminalsAppService;
        }

        public async Task<ImportResult> ImportTerminalsFromExcelAsync(Stream excelStream)
        {
            Console.WriteLine("[TerminalImportService] ImportTerminalsFromExcelAsync called");
            Console.WriteLine("[TerminalImportService] Stream length: " + excelStream.Length);
            
            var result = new ImportResult
            {
                SuccessCount = 0,
                ErrorCount = 0,
                Warnings = new List<string>(),
                Errors = new List<string>()
            };

            try
            {
                // Try to read as Excel first, fallback to CSV
                Console.WriteLine("[TerminalImportService] Reading file as lines...");
                var lines = await ReadFileAsLinesAsync(excelStream);
                Console.WriteLine("[TerminalImportService] Lines read: " + lines.Count);

                if (lines.Count < 2)
                {
                    result.Errors.Add("Le fichier doit contenir au moins une ligne de données.");
                    return result;
                }

                // Parse headers
                var headers = ParseCsvLine(lines[0]);
                ValidateHeaders(headers, result);

                if (result.Errors.Any())
                {
                    return result;
                }

                // Process data rows
                for (int i = 1; i < lines.Count; i++)
                {
                    try
                    {
                        var values = ParseCsvLine(lines[i]);
                        var terminalData = ReadTerminalDataFromValues(values, headers);
                        if (terminalData != null)
                        {
                            await ProcessTerminalData(terminalData, result);
                        }
                    }
                    catch (Exception ex)
                    {
                        result.ErrorCount++;
                        result.Errors.Add($"Ligne {i + 1}: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                result.Errors.Add($"Erreur lors de la lecture du fichier: {ex.Message}");
            }

            return result;
        }

        private async Task<List<string>> ReadFileAsLinesAsync(Stream stream)
        {
            var lines = new List<string>();
            
            // ClosedXML doesn't require license configuration
            
            // Reset stream position
            stream.Position = 0;
            
            // Try to detect if it's Excel or CSV by checking the first few bytes
            var buffer = new byte[8];
            await stream.ReadAsync(buffer, 0, 8);
            stream.Position = 0;
            
            // Check for Excel signature (PK for ZIP-based formats)
            if (buffer[0] == 0x50 && buffer[1] == 0x4B)
            {
                // Read as Excel file
                return await ReadExcelFileAsync(stream);
            }
            
            // Read as text (works for CSV files)
            using var reader = new StreamReader(stream);
            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();
                if (!string.IsNullOrWhiteSpace(line))
                {
                    lines.Add(line);
                }
            }
            
            return lines;
        }

        private async Task<List<string>> ReadExcelFileAsync(Stream stream)
        {
            var lines = new List<string>();
            
            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheets.FirstOrDefault();
            
            if (worksheet == null)
            {
                throw new UserFriendlyException("Aucune feuille de calcul trouvée dans le fichier Excel.");
            }
            
            var rowCount = worksheet.RowsUsed().Count();
            var colCount = worksheet.ColumnsUsed().Count();
            
            if (rowCount == 0 || colCount == 0)
            {
                throw new UserFriendlyException("Le fichier Excel est vide ou ne contient pas de données.");
            }
            
            // Read all rows and convert to CSV-like format
            for (int row = 1; row <= rowCount; row++)
            {
                var rowValues = new List<string>();
                
                for (int col = 1; col <= colCount; col++)
                {
                    var cellValue = worksheet.Cell(row, col).Value;
                    var stringValue = cellValue.ToString();
                    
                    // Handle dates
                    if (cellValue.IsDateTime)
                    {
                        stringValue = cellValue.GetDateTime().ToString("yyyy-MM-dd");
                    }
                    
                    // Escape commas and quotes for CSV format
                    if (stringValue.Contains(",") || stringValue.Contains("\"") || stringValue.Contains("\n"))
                    {
                        stringValue = "\"" + stringValue.Replace("\"", "\"\"") + "\"";
                    }
                    
                    rowValues.Add(stringValue);
                }
                
                // Join with commas to create CSV-like line
                var csvLine = string.Join(",", rowValues);
                lines.Add(csvLine);
            }
            
            return lines;
        }

        private string[] ParseCsvLine(string line)
        {
            var values = new List<string>();
            var current = "";
            var inQuotes = false;
            
            for (int i = 0; i < line.Length; i++)
            {
                var c = line[i];
                
                if (c == '"')
                {
                    inQuotes = !inQuotes;
                }
                else if (c == ',' && !inQuotes)
                {
                    values.Add(current.Trim());
                    current = "";
                }
                else
                {
                    current += c;
                }
            }
            
            values.Add(current.Trim());
            return values.ToArray();
        }

        private void ValidateHeaders(string[] headers, ImportResult result)
        {
            var requiredHeaders = new[]
            {
                "actorid", "pdvid", "terminalbrandid", "terminalmodelid",
                "terminalosid", "terminaltypeid", "terminalcapacityid", "terminalstatusid"
            };

            var headerDict = new Dictionary<string, int>();
            for (int i = 0; i < headers.Length; i++)
            {
                headerDict[headers[i].ToLower()] = i;
            }

            foreach (var requiredHeader in requiredHeaders)
            {
                if (!headerDict.ContainsKey(requiredHeader))
                {
                    result.Errors.Add($"Colonne manquante: {requiredHeader}");
                }
            }
        }

        private TerminalImportData ReadTerminalDataFromValues(string[] values, string[] headers)
        {
            var data = new TerminalImportData();
            var headerDict = new Dictionary<string, int>();
            
            for (int i = 0; i < headers.Length; i++)
            {
                headerDict[headers[i].ToLower()] = i;
            }

            // Read required fields
            data.ActorId = GetGuidValue(values, headerDict, "actorid");
            data.PdvId = GetGuidValue(values, headerDict, "pdvid");
            data.TerminalBrandId = GetGuidValue(values, headerDict, "terminalbrandid");
            data.TerminalModelId = GetGuidValue(values, headerDict, "terminalmodelid");
            data.TerminalOsId = GetGuidValue(values, headerDict, "terminalosid");
            data.TerminalTypeId = GetGuidValue(values, headerDict, "terminaltypeid");
            data.TerminalCapacityId = GetGuidValue(values, headerDict, "terminalcapacityid");
            data.TerminalStatusId = GetGuidValue(values, headerDict, "terminalstatusid");

            // Read optional fields
            data.SerialNumber = GetStringValue(values, headerDict, "serialnumber");
            data.MacAddress = GetStringValue(values, headerDict, "macaddress");
            data.IpAddress = GetStringValue(values, headerDict, "ipaddress");
            data.InstallationDate = GetDateTimeValue(values, headerDict, "installationdate");
            data.LastActivity = GetDateTimeValue(values, headerDict, "lastactivity");
            data.BatteryLevel = GetDecimalValue(values, headerDict, "batterylevel");
            data.SignalStrength = GetDecimalValue(values, headerDict, "signalstrength");
            data.Temperature = GetDecimalValue(values, headerDict, "temperature");
            data.Uptime = GetDecimalValue(values, headerDict, "uptime");
            data.LastRebootTime = GetDateTimeValue(values, headerDict, "lastreboottime");
            data.ConfigurationHash = GetStringValue(values, headerDict, "configurationhash");
            data.Imprint = GetStringValue(values, headerDict, "imprint");
            data.PublicKey = GetStringValue(values, headerDict, "publickey");
            data.ParentActorId = GetGuidValue(values, headerDict, "parentactorid");

            return data;
        }

        private Guid? GetGuidValue(string[] values, Dictionary<string, int> headers, string headerName)
        {
            if (!headers.ContainsKey(headerName)) return null;
            
            var value = values[headers[headerName]]?.Trim();
            if (string.IsNullOrEmpty(value)) return null;
            
            return Guid.TryParse(value, out var guid) ? guid : null;
        }

        private string GetStringValue(string[] values, Dictionary<string, int> headers, string headerName)
        {
            if (!headers.ContainsKey(headerName)) return null;
            
            return values[headers[headerName]]?.Trim();
        }

        private DateTime? GetDateTimeValue(string[] values, Dictionary<string, int> headers, string headerName)
        {
            if (!headers.ContainsKey(headerName)) return null;
            
            var value = values[headers[headerName]]?.Trim();
            if (string.IsNullOrEmpty(value)) return null;
            
            if (DateTime.TryParse(value, out var parsedDate))
                return parsedDate;
                
            return null;
        }

        private decimal? GetDecimalValue(string[] values, Dictionary<string, int> headers, string headerName)
        {
            if (!headers.ContainsKey(headerName)) return null;
            
            var value = values[headers[headerName]]?.Trim();
            if (string.IsNullOrEmpty(value)) return null;
            
            if (decimal.TryParse(value, out var parsedDecimal))
                return parsedDecimal;
                
            return null;
        }

        private async Task ProcessTerminalData(TerminalImportData data, ImportResult result)
        {
            try
            {
                // For now, we'll create a simple terminal with just the required fields
                // This is a simplified version that should work with the current TerminalCreateDto structure
                var createDto = new TerminalCreateDto
                {
                    ActorId = data.ActorId ?? throw new UserFriendlyException("ActorId est requis"),
                    PdvId = data.PdvId ?? Guid.Empty, // PdvId est optionnel
                    TerminalBrandId = data.TerminalBrandId ?? throw new UserFriendlyException("TerminalBrandId est requis"),
                    TerminalModelId = data.TerminalModelId ?? throw new UserFriendlyException("TerminalModelId est requis"),
                    TerminalOsId = data.TerminalOsId ?? throw new UserFriendlyException("TerminalOsId est requis"),
                    TerminalTypeId = data.TerminalTypeId ?? throw new UserFriendlyException("TerminalTypeId est requis"),
                    TerminalCapacityId = data.TerminalCapacityId ?? throw new UserFriendlyException("TerminalCapacityId est requis"),
                    TerminalStatusId = data.TerminalStatusId ?? throw new UserFriendlyException("TerminalStatusId est requis"),
                    SerialNumber = data.SerialNumber ?? $"TERM_{Guid.NewGuid().ToString("N")[..8]}",
                    MacAddress = data.MacAddress,
                    IpAddress = data.IpAddress,
                    InstallationDate = data.InstallationDate ?? DateTime.Now,
                    LastActivity = data.LastActivity ?? DateTime.Now,
                    BatteryLevel = (int)(data.BatteryLevel ?? 100),
                    SignalStrength = (int)(data.SignalStrength ?? 100),
                    Temperature = data.Temperature.HasValue ? (double)data.Temperature.Value : 25.0,
                    Uptime = (long)(data.Uptime ?? 0),
                    LastRebootTime = data.LastRebootTime ?? DateTime.Now,
                    ConfigurationHash = data.ConfigurationHash ?? $"HASH_{Guid.NewGuid().ToString("N")[..8]}",
                    Imprint = data.Imprint ?? $"IMPRINT_{Guid.NewGuid().ToString("N")[..8]}",
                    PublicKey = data.PublicKey ?? $"PUBLIC_KEY_{Guid.NewGuid().ToString("N")[..8]}",
                    ParentActorId = data.ParentActorId ?? data.ActorId ?? Guid.Empty
                };


                await _terminalsAppService.CreateAsync(createDto);
                result.SuccessCount++;
            }
            catch (Exception ex)
            {
                result.ErrorCount++;
                result.Errors.Add($"Erreur lors de la création du terminal: {ex.Message}");
            }
        }
    }

    public class TerminalImportData
    {
        public Guid? ActorId { get; set; }
        public Guid? PdvId { get; set; }
        public Guid? TerminalBrandId { get; set; }
        public Guid? TerminalModelId { get; set; }
        public Guid? TerminalOsId { get; set; }
        public Guid? TerminalTypeId { get; set; }
        public Guid? TerminalCapacityId { get; set; }
        public Guid? TerminalStatusId { get; set; }
        public string SerialNumber { get; set; }
        public string MacAddress { get; set; }
        public string IpAddress { get; set; }
        public DateTime? InstallationDate { get; set; }
        public DateTime? LastActivity { get; set; }
        public decimal? BatteryLevel { get; set; }
        public decimal? SignalStrength { get; set; }
        public decimal? Temperature { get; set; }
        public decimal? Uptime { get; set; }
        public DateTime? LastRebootTime { get; set; }
        public string ConfigurationHash { get; set; }
        public string Imprint { get; set; }
        public string PublicKey { get; set; }
        public Guid? ParentActorId { get; set; }
    }

  
}
