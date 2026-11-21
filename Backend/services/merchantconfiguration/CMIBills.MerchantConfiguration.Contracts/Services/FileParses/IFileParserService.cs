using CMIBills.MerchantConfiguration.Services.Dtos.FileParses;
using CsvHelper.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.FileParses
{
    public interface IFileParserService
    {
        FileParseResult<T> ParseCsv<T>(
            TextReader reader,
            CsvConfiguration config = null) where T : class;
        FileParseResult<T> ParseExcel<T>(Stream fileStream, string sheetName = null) where T : class;
    }
}
