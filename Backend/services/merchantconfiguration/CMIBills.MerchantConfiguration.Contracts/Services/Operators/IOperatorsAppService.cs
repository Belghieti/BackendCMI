using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.Operators
{
    public partial interface IOperatorsAppService : IApplicationService
    {

        Task<PagedResultDto<OperatorDto>> GetListAsync(GetOperatorsInput input);

        Task<OperatorDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<OperatorDto> CreateAsync(OperatorCreateDto input);

        Task<OperatorDto> UpdateAsync(Guid id, OperatorUpdateDto input);
    }
}