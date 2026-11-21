using CMIBills.MerchantConfiguration.Services.Dtos.Operators;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using Volo.Abp.Application.Dtos;

namespace CMIBills.MerchantConfiguration.Operators
{
    public partial interface IOperatorsAppService
    {
        //Write your custom code here...

        // Nullable BY CONTRACT: "no operator answers to this code / this actor id" is an ANSWER, and
        // the gRPC handlers above these already branch on null to return StatusCode.NotFound. They
        // used to return a non-nullable DTO and throw out of AutoMapper on the null instead, which
        // reported a missing row as StatusCode.Internal and made those NotFound branches dead code.
        Task<OperatorInfoDto?> GetOperatorByCodeAsync(string code);
        Task<OperatorInfoDto?> GetOperatorByMerchantCodeAsync(string code);
        Task<OperatorInfoDto?> GetOperatorByActorIdAsync(Guid actorId);

        // New WithActor methods
        Task<OperatorWithActorDto> CreateWithActorAsync(OperatorWithActorCreateDto input);
        Task<OperatorWithActorDto> GetWithActorAsync(Guid id);
        Task<OperatorWithActorDto> UpdateWithActorAsync(Guid id, OperatorWithActorUpdateDto input);
        Task DeleteWithActorAsync(Guid id);

        Task<PagedResultDto<OperatorWithActorDto>> GetListWithActorAsync(GetOperatorsWithActorInput input);
    }
}