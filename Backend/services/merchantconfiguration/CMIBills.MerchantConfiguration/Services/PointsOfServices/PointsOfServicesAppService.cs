using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.MerchantConfiguration.Permissions;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Authorization;

namespace CMIBills.MerchantConfiguration.PointsOfServices
{

    [Authorize(MerchantConfigurationPermissions.PointsOfServices.Default)]
    [IgnoreAntiforgeryToken]
    public abstract class PointsOfServicesAppServiceBase : ApplicationService
    {

        protected IPointsOfServiceRepository _pointsOfServiceRepository;
        protected PointsOfServiceManager _pointsOfServiceManager;

        public PointsOfServicesAppServiceBase(IPointsOfServiceRepository pointsOfServiceRepository, PointsOfServiceManager pointsOfServiceManager)
        {

            _pointsOfServiceRepository = pointsOfServiceRepository;
            _pointsOfServiceManager = pointsOfServiceManager;

        }

        public virtual async Task<PagedResultDto<PointsOfServiceDto>> GetListAsync(GetPointsOfServicesInput input)
        {
            var totalCount = await _pointsOfServiceRepository.GetCountAsync(input.FilterText, input.ActorId, input.PdvTypeId, input.OperatingHours, input.Timezone, input.MaxDailyLimitMin, input.MaxDailyLimitMax, input.MaxMonthlyLimitMin, input.MaxMonthlyLimitMax, input.CurrentDailyVolumeMin, input.CurrentDailyVolumeMax, input.CurrentMonthlyVolumeMin, input.CurrentMonthlyVolumeMax, input.LatitudeMin, input.LatitudeMax, input.LongitudeMin, input.LongitudeMax, input.GeofenceRadiusMin, input.GeofenceRadiusMax, input.MaintenanceSchedule, input.LastMaintenanceDateMin, input.LastMaintenanceDateMax, input.NextMaintenanceDateMin, input.NextMaintenanceDateMax, input.ParentActorId);
            var items = await _pointsOfServiceRepository.GetListAsync(input.FilterText, input.ActorId, input.PdvTypeId, input.OperatingHours, input.Timezone, input.MaxDailyLimitMin, input.MaxDailyLimitMax, input.MaxMonthlyLimitMin, input.MaxMonthlyLimitMax, input.CurrentDailyVolumeMin, input.CurrentDailyVolumeMax, input.CurrentMonthlyVolumeMin, input.CurrentMonthlyVolumeMax, input.LatitudeMin, input.LatitudeMax, input.LongitudeMin, input.LongitudeMax, input.GeofenceRadiusMin, input.GeofenceRadiusMax, input.MaintenanceSchedule, input.LastMaintenanceDateMin, input.LastMaintenanceDateMax, input.NextMaintenanceDateMin, input.NextMaintenanceDateMax, input.ParentActorId, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<PointsOfServiceDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<PointsOfService>, List<PointsOfServiceDto>>(items)
            };
        }

        public virtual async Task<PointsOfServiceDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<PointsOfService, PointsOfServiceDto>(await _pointsOfServiceRepository.GetAsync(id));
        }

        [Authorize(MerchantConfigurationPermissions.PointsOfServices.Delete)]
        [IgnoreAntiforgeryToken]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(EntityKind = ActorEntityKind.Pdv)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _pointsOfServiceRepository.DeleteAsync(id);
        }

        [Authorize(MerchantConfigurationPermissions.PointsOfServices.Create)]
        [IgnoreAntiforgeryToken]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(ActorIdArgument = "input", ActorIdProperty = "ActorId")]
        public virtual async Task<PointsOfServiceDto> CreateAsync(PointsOfServiceCreateDto input)
        {

            var pointsOfService = await _pointsOfServiceManager.CreateAsync(
            input.ActorId, input.PdvTypeId, input.OperatingHours, input.Timezone, input.MaxDailyLimit, input.MaxMonthlyLimit, input.CurrentDailyVolume, input.CurrentMonthlyVolume, input.Latitude, input.Longitude, input.GeofenceRadius, input.MaintenanceSchedule, input.LastMaintenanceDate, input.NextMaintenanceDate, input.ParentActorId, input.BillGroupId
            );

            return ObjectMapper.Map<PointsOfService, PointsOfServiceDto>(pointsOfService);
        }

        [Authorize(MerchantConfigurationPermissions.PointsOfServices.Edit)]
        [IgnoreAntiforgeryToken]
        // F-17: the READ of this entity was gated and the WRITE was not (sweep rows 7 and 13).
        [RequireActorAccess(EntityKind = ActorEntityKind.Pdv)]
        public virtual async Task<PointsOfServiceDto> UpdateAsync(Guid id, PointsOfServiceUpdateDto input)
        {

            var pointsOfService = await _pointsOfServiceManager.UpdateAsync(
            id,
            input.ActorId, input.PdvTypeId, input.OperatingHours, input.Timezone, input.MaxDailyLimit, input.MaxMonthlyLimit, input.CurrentDailyVolume, input.CurrentMonthlyVolume, input.Latitude, input.Longitude, input.GeofenceRadius, input.MaintenanceSchedule, input.LastMaintenanceDate, input.NextMaintenanceDate, input.ParentActorId, input.BillGroupId, input.ConcurrencyStamp
            );

            return ObjectMapper.Map<PointsOfService, PointsOfServiceDto>(pointsOfService);
        }
    }
}