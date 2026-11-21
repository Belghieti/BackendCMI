using CMIBills.Payment.Enums.Actors;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace CMIBills.Payment.ActorPaymentModes
{
    public partial interface IActorPaymentModeRepository : IRepository<ActorPaymentMode, Guid>
    {

        Task DeleteAllAsync(
            string? filterText = null,
            Guid? actorId = null,
            int? paymentModeIdMin = null,
            int? paymentModeIdMax = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default);
        Task<List<ActorPaymentMode>> GetListAsync(
                    string? filterText = null,
                    Guid? actorId = null,
                    int? paymentModeIdMin = null,
                    int? paymentModeIdMax = null,
                    bool? isEnabled = null,
                    ActorType? actorType = null,
                    Guid? actorTypeId = null,
                    string? sorting = null,
                    int maxResultCount = int.MaxValue,
                    int skipCount = 0,
                    CancellationToken cancellationToken = default
                );

        Task<long> GetCountAsync(
            string? filterText = null,
            Guid? actorId = null,
            int? paymentModeIdMin = null,
            int? paymentModeIdMax = null,
            bool? isEnabled = null,
            ActorType? actorType = null,
            Guid? actorTypeId = null,
            CancellationToken cancellationToken = default);
    }
}