using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.OperatorTypes
{
    public partial interface IOperatorTypesAppService : IApplicationService
    {

        Task<PagedResultDto<OperatorTypeDto>> GetListAsync(GetOperatorTypesInput input);

        Task<OperatorTypeDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<OperatorTypeDto> CreateAsync(OperatorTypeCreateDto input);

        Task<OperatorTypeDto> UpdateAsync(Guid id, OperatorTypeUpdateDto input);
    }
}