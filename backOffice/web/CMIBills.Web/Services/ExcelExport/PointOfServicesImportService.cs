using ClosedXML.Excel;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using CMIBills.POSAuthentication.Terminals;
using System.Globalization;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.DependencyInjection;

namespace CMIBills.Web.Services.ExcelExport
{
    public class PointOfServicesImportService : ApplicationService, ITransientDependency
    {
        private readonly IPointsOfServicesAppService _pointsOfServicesAppService;

        public PointOfServicesImportService(IPointsOfServicesAppService pointsOfServicesAppService)
        {
            _pointsOfServicesAppService = pointsOfServicesAppService;
        }

        public async Task<ImportResult> ImportPointOfServicesFromExcelAsync(Stream excelStream)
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
                        var terminalData = ReadPointOfServicesDataFromValues(values, headers);
                        if (terminalData != null)
                        {
                            await ProcessPointOfServicesData(terminalData, result);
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

            using var workbook = new ClosedXML.Excel.XLWorkbook(stream);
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
                "ActorId", "PdvTypeId", "OperatingHours", "Timezone",
                "MaxDailyLimit", "MaxMonthlyLimit", "CurrentDailyVolume", "CurrentMonthlyVolume",
                "Latitude","Longitude","GeofenceRadius","MaintenanceSchedule",
                "LastMaintenanceDate","NextMaintenanceDate","ParentActorId"
            };

            var headerDict = new Dictionary<string, int>();
            for (int i = 0; i < headers.Length; i++)
            {
                headerDict[headers[i].ToLower()] = i;
            }

            // Vérifier chaque colonne requise avec une correspondance flexible
            foreach (var requiredHeader in requiredHeaders)
            {
                bool found = false;
                var requiredLower = requiredHeader.ToLower();
                
                // Chercher une correspondance exacte d'abord
                if (headerDict.ContainsKey(requiredLower))
                {
                    found = true;
                }
                else
                {
                    // Chercher une correspondance partielle (pour les colonnes tronquées)
                    foreach (var header in headers)
                    {
                        var headerLower = header.ToLower();
                        if (headerLower.StartsWith(requiredLower.Substring(0, Math.Min(8, requiredLower.Length))) ||
                            requiredLower.StartsWith(headerLower.Substring(0, Math.Min(8, headerLower.Length))))
                        {
                            found = true;
                            break;
                        }
                    }
                }

                if (!found)
                {
                    result.Errors.Add($"Colonne manquante: {requiredHeader} (colonnes trouvées: {string.Join(", ", headers)})");
                }
            }
        }
        private PointOfServicesImportData ReadPointOfServicesDataFromValues(string[] values, string[] headers)
        {
            var data = new PointOfServicesImportData();
            var headerDict = new Dictionary<string, int>();

            for (int i = 0; i < headers.Length; i++)
            {
                headerDict[headers[i].ToLower()] = i;
            }

            data.ActorId = GetValue<Guid>(values, headerDict, "actorid");
            data.PdvTypeId = GetValue<Guid>(values, headerDict, "pdvtypeid");
            data.OperatingHours = GetStringValue(values, headerDict, "operatinghours");
            data.Timezone = GetStringValue(values, headerDict, "timezone");
            data.MaxDailyLimit = GetValue<decimal>(values, headerDict, "maxdailylimit");
            data.MaxMonthlyLimit = GetValue<decimal>(values, headerDict, "maxmonthlylimit");
            data.CurrentDailyVolume = GetValue<decimal>(values, headerDict, "currentdailyvolume");
            data.CurrentMonthlyVolume = GetValue<decimal>(values, headerDict, "currentmonthlyvolume");
            data.Latitude = GetValue<double>(values, headerDict, "latitude");
            data.Longitude = GetValue<double>(values, headerDict, "longitude");
            data.GeofenceRadius = GetValue<int>(values, headerDict, "geofenceradius");
            data.MaintenanceSchedule = GetStringValue(values, headerDict, "maintenanceschedule");
            data.LastMaintenanceDate = GetValue<DateTime>(values, headerDict, "lastmaintenancedate");
            data.NextMaintenanceDate = GetValue<DateTime>(values, headerDict, "nextmaintenancedate");
            data.ParentActorId = GetValue<Guid>(values, headerDict, "parentactorid");

            return data;
        }

        private int GetHeaderIndex(Dictionary<string, int> headers, string headerName)
        {
            var headerNameLower = headerName.ToLower();
            
            // Chercher une correspondance exacte d'abord
            if (headers.ContainsKey(headerNameLower))
            {
                return headers[headerNameLower];
            }

            // Chercher une correspondance partielle
            foreach (var kvp in headers)
            {
                var headerLower = kvp.Key;
                if (headerLower.StartsWith(headerNameLower.Substring(0, Math.Min(8, headerNameLower.Length))) ||
                    headerNameLower.StartsWith(headerLower.Substring(0, Math.Min(8, headerLower.Length))))
                {
                    return kvp.Value;
                }
            }

            return -1;
        }

        private string GetStringValue(string[] values, Dictionary<string, int> headers, string headerName)
        {
            var index = GetHeaderIndex(headers, headerName);
            if (index == -1) return null;

            return values[index]?.Trim();
        }
        private T? GetValue<T>(string[] values, Dictionary<string, int> headers, string headerName) where T : struct
        {
            var index = GetHeaderIndex(headers, headerName);
            if (index == -1)
                return null;

            var value = values[index]?.Trim();
            if (string.IsNullOrEmpty(value))
                return null;

            try
            {
                // Gestion spéciale pour Guid
                if (typeof(T) == typeof(Guid))
                {
                    if (Guid.TryParse(value, out var parsedGuid))
                        return (T)(object)parsedGuid;
                    return null;
                }

                // Gestion spéciale pour decimal
                if (typeof(T) == typeof(decimal))
                {
                    if (decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedDecimal))
                        return (T)(object)parsedDecimal;
                    return null;
                }

                // Gestion spéciale pour double
                if (typeof(T) == typeof(double))
                {
                    if (double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedDouble))
                        return (T)(object)parsedDouble;
                    return null;
                }

                // Gestion spéciale pour int
                if (typeof(T) == typeof(int))
                {
                    if (int.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsedInt))
                        return (T)(object)parsedInt;
                    return null;
                }

                // Pour d'autres types numériques simples
                return (T)Convert.ChangeType(value, typeof(T), CultureInfo.InvariantCulture);
            }
            catch
            {
                return null;
            }
        }

        private async Task ProcessPointOfServicesData(PointOfServicesImportData data, ImportResult result)
        {
            try
            {
                // For now, we'll create a simple terminal with just the required fields
                // This is a simplified version that should work with the current TerminalCreateDto structure
                var createDto = new PointsOfServiceCreateDto
                {
                    ActorId = data.ActorId ?? throw new UserFriendlyException("ActorId est requis"),
                    PdvTypeId = data.PdvTypeId ?? Guid.Empty,
                    OperatingHours = data.OperatingHours ?? DateTime.Now.ToString(),
                    Timezone = data.Timezone,
                    MaxDailyLimit = (int)(data.MaxDailyLimit ?? 100),
                    MaxMonthlyLimit = (int)(data.MaxMonthlyLimit ?? 100),
                    CurrentDailyVolume = (int)(data.CurrentDailyVolume ?? 100),
                    CurrentMonthlyVolume = (int)(data.CurrentMonthlyVolume ?? 100),
                    Latitude = (double)(data.Latitude ?? 0),
                    Longitude = (double)(data.Longitude ?? 0),
                    GeofenceRadius = data.GeofenceRadius ?? 100,
                    MaintenanceSchedule = data.MaintenanceSchedule ?? $"PDV_{Guid.NewGuid().ToString("N")[..8]}",
                    LastMaintenanceDate = data.LastMaintenanceDate ?? DateTime.Now,
                    NextMaintenanceDate = data.NextMaintenanceDate ?? DateTime.Now.AddMonths(1),
                    ParentActorId = data.ParentActorId ?? data.ActorId ?? Guid.Empty,
                };


                await _pointsOfServicesAppService.CreateAsync(createDto);
                result.SuccessCount++;
            }
            catch (Exception ex)
            {
                result.ErrorCount++;
                result.Errors.Add($"Erreur lors de la création du terminal: {ex.Message}");
            }
        }
    }

    public class PointOfServicesImportData
    {
        public Guid? ActorId { get; set; }
        public Guid? PdvTypeId { get; set; }
        public string OperatingHours { get; set; }
        public string Timezone { get; set; }
        public decimal? MaxDailyLimit { get; set; }
        public decimal? MaxMonthlyLimit { get; set; }
        public decimal? CurrentDailyVolume { get; set; }
        public decimal? CurrentMonthlyVolume { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
        public int? GeofenceRadius { get; set; }
        public string? MaintenanceSchedule { get; set; }
        public DateTime? LastMaintenanceDate { get; set; }
        public DateTime? NextMaintenanceDate { get; set; }
        public Guid? ParentActorId { get; set; }
    }
}
