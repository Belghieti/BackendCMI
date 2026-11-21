using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.PdvTypes
{
    public partial interface IPdvTypesAppService : IApplicationService
    {

        Task<PagedResultDto<PdvTypeDto>> GetListAsync(GetPdvTypesInput input);

        Task<PdvTypeDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<PdvTypeDto> CreateAsync(PdvTypeCreateDto input);

        Task<PdvTypeDto> UpdateAsync(Guid id, PdvTypeUpdateDto input);
    }
}