using CMIBills.MerchantConfiguration.Services.Dtos.Billers;
using CMIBills.MerchantConfiguration.Services.Dtos.Operators;
using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;
using Volo.Abp.Application.Dtos;

namespace CMIBills.MerchantConfiguration.Billers
{
    public partial interface IBillersAppService
    {
        //Write your custom code here...

        Task<List<ListeCreancier>> GetFatouratiBillersAsync(GetBillersWithPaginationRequest request);

        Task<BillerInfoDto> GetBillerByCodeAsync(string code);

        // New WithActor methods
        Task<BillerWithActorDto> CreateWithActorAsync(BillerWithActorCreateDto input);
        Task<BillerWithActorDto> GetWithActorAsync(Guid id);
        Task<BillerWithActorDto> UpdateWithActorAsync(Guid id, BillerWithActorUpdateDto input);
        Task DeleteWithActorAsync(Guid id);

        Task<PagedResultDto<BillerWithActorDto>> GetListWithActorAsync(GetBillersWithActorInput input);
        Task<PagedResultDto<BillerWithActorAndWithBillsDto>> GetBillersWithBillsByActorAsync(
            Guid entityId,
            string entityType,
            PagedAndSortedResultRequestDto input);
    }
}