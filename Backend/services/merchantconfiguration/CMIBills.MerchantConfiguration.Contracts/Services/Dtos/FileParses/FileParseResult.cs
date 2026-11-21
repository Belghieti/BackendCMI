using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.MerchantConfiguration.Services.Dtos.FileParses
{
    public class FileParseResult<T>
    {
        public bool IsValid { get; set; }
        public List<T> Data { get; set; } = new List<T>();
        public List<FileParseError> Errors { get; set; } = new List<FileParseError>();
        public int TotalRows { get; set; }
        public int ValidRows { get; set; }
        public int InvalidRows { get; set; }
    }
}
