using Volo.Abp.Application.Dtos;
using System;

namespace CMIBills.POSAuthentication.AuthChallenges
{
    public abstract class GetAuthChallengesInputBase : PagedAndSortedResultRequestDto
    {
        public string? FilterText { get; set; }

        public Guid? TerminalId { get; set; }
        public string? ChallengeType { get; set; }
        public string? ChallengeData { get; set; }
        public string? ResponseData { get; set; }
        public string? Status { get; set; }
        public DateTime? ExpiresAtMin { get; set; }
        public DateTime? ExpiresAtMax { get; set; }

        public GetAuthChallengesInputBase()
        {

        }
    }
}