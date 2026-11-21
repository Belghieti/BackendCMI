using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.Dtos.Grpc.Form
{
    public class FormCompleteInfo
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public Guid? BillId { get; set; }
        public int? FormType { get; set; }
        public int Version { get; set; }
        public bool IsActive { get; set; }
        public int? Layout { get; set; }
        public string SubmitButtonText { get; set; }
        public string CancelButtonText { get; set; }
        public bool ShowProgressBar { get; set; }
        public string SubmissionLimit { get; set; }
        public string ConcurrencyStamp { get; set; }
        public List<FormLineCompleteInfo> FormLines { get; set; } = new();
        public DateTime CreationTime { get; set; }
        public Guid? CreatorId { get; set; }
        public DateTime? LastModificationTime { get; set; }
        public Guid? LastModifierId { get; set; }
    }
}
