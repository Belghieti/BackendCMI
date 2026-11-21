using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.PointsOfServices
{
    public partial interface IPointsOfServicesAppService : IApplicationService
    {

        Task<PagedResultDto<PointsOfServiceDto>> GetListAsync(GetPointsOfServicesInput input);

        Task<PointsOfServiceDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<PointsOfServiceDto> CreateAsync(PointsOfServiceCreateDto input);

        Task<PointsOfServiceDto> UpdateAsync(Guid id, PointsOfServiceUpdateDto input);
    }
}