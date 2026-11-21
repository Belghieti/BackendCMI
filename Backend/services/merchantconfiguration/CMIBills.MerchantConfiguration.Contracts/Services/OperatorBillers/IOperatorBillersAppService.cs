using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.OperatorBillers
{
    public partial interface IOperatorBillersAppService : IApplicationService
    {

        Task<PagedResultDto<OperatorBillerDto>> GetListAsync(GetOperatorBillersInput input);

        Task<OperatorBillerDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<OperatorBillerDto> CreateAsync(OperatorBillerCreateDto input);

        Task<OperatorBillerDto> UpdateAsync(Guid id, OperatorBillerUpdateDto input);
    }
}