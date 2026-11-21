using CMIBills.Payment.Enums.Actors;
using CMIBills.Payment.Services.Dtos.TimeoutConfigs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.Payment.Services.TimeoutConfigs
{
    public interface ITimeoutConfigAppService
    {
        Task<TimeoutConfigDto> GetResolvedAsync(ResolveTimeoutConfigInput input);

        Task<TimeoutConfigDto> GetDefaultAsync();
    }
}
