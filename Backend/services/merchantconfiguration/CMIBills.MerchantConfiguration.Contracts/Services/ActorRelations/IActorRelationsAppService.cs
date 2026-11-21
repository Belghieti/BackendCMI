using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.ActorRelations
{
    public partial interface IActorRelationsAppService : IApplicationService
    {

        Task<PagedResultDto<ActorRelationDto>> GetListAsync(GetActorRelationsInput input);

        Task<ActorRelationDto> GetAsync(Guid id);

        Task DeleteAsync(Guid id);

        Task<ActorRelationDto> CreateAsync(ActorRelationCreateDto input);

        Task<ActorRelationDto> UpdateAsync(Guid id, ActorRelationUpdateDto input);
    }
}