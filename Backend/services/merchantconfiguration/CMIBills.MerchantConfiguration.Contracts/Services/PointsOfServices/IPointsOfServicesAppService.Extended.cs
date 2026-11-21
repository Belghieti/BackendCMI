using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using Volo.Abp.Application.Dtos;

namespace CMIBills.MerchantConfiguration.PointsOfServices
{
    public partial interface IPointsOfServicesAppService
    {
        //Write your custom code here...
        Task<PdvInfoDto> GetPdvByCodeAsync(string code);
        Task<PdvInfoDto> GetPdvByIdAsync(Guid id);

        // New WithActor methods
        Task<PointsOfServiceWithActorDto> CreateWithActorAsync(PointsOfServiceWithActorCreateDto input);
        Task<PointsOfServiceWithActorDto> GetWithActorAsync(Guid id);
        Task<PointsOfServiceWithActorDto> UpdateWithActorAsync(Guid id, PointsOfServiceWithActorUpdateDto input);
        Task DeleteWithActorAsync(Guid id);

        Task<PagedResultDto<PointsOfServiceWithActorDto>> GetListWithActorAsync(GetPointsOfServiceWithActorInput input);

        Task<PdvInfoDto> GetPdvByActorIdAsync(Guid actorId);
    }
}