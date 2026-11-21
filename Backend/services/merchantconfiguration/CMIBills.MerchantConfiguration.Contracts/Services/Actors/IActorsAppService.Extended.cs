using Volo.Abp.Application.Dtos;

namespace CMIBills.MerchantConfiguration.Actors
{
    public partial interface IActorsAppService
    {
        //Write your custom code here...

        Task<PagedResultDto<ActorDto>> GetPagedListByIdsAsync(List<Guid> actorIds, GetActorsInput input);
    }
}