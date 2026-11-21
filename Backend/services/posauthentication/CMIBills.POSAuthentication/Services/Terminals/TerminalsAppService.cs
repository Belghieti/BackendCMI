using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Linq.Dynamic.Core;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using CMIBills.POSAuthentication.Permissions;
using CMIBills.POSAuthentication.Terminals;

namespace CMIBills.POSAuthentication.Terminals
{
    //[Authorize(POSAuthenticationPermissions.Terminals.Default)]
    public abstract class TerminalsAppServiceBase : ApplicationService
    {

        protected ITerminalRepository _terminalRepository;
        protected TerminalManager _terminalManager;

        public TerminalsAppServiceBase(ITerminalRepository terminalRepository, TerminalManager terminalManager)
        {

            _terminalRepository = terminalRepository;
            _terminalManager = terminalManager;

        }

        public virtual async Task<PagedResultDto<TerminalDto>> GetListAsync(GetTerminalsInput input)
        {
            var totalCount = await _terminalRepository.GetCountAsync(input.FilterText, input.ActorId, input.PdvId, input.TerminalBrandId, input.TerminalModelId, input.TerminalOsId, input.TerminalTypeId, input.TerminalCapacityId, input.TerminalStatusId, input.SerialNumber, input.MacAddress, input.IpAddress, input.InstallationDateMin, input.InstallationDateMax, input.LastActivityMin, input.LastActivityMax, input.BatteryLevelMin, input.BatteryLevelMax, input.SignalStrengthMin, input.SignalStrengthMax, input.TemperatureMin, input.TemperatureMax, input.UptimeMin, input.UptimeMax, input.LastRebootTimeMin, input.LastRebootTimeMax, input.ConfigurationHash, input.Imprint, input.PublicKey, input.ParentActorId);
            var items = await _terminalRepository.GetListAsync(input.FilterText, input.ActorId, input.PdvId, input.TerminalBrandId, input.TerminalModelId, input.TerminalOsId, input.TerminalTypeId, input.TerminalCapacityId, input.TerminalStatusId, input.SerialNumber, input.MacAddress, input.IpAddress, input.InstallationDateMin, input.InstallationDateMax, input.LastActivityMin, input.LastActivityMax, input.BatteryLevelMin, input.BatteryLevelMax, input.SignalStrengthMin, input.SignalStrengthMax, input.TemperatureMin, input.TemperatureMax, input.UptimeMin, input.UptimeMax, input.LastRebootTimeMin, input.LastRebootTimeMax, input.ConfigurationHash, input.Imprint, input.PublicKey, input.ParentActorId, input.Sorting, input.MaxResultCount, input.SkipCount);

            return new PagedResultDto<TerminalDto>
            {
                TotalCount = totalCount,
                Items = ObjectMapper.Map<List<Terminal>, List<TerminalDto>>(items)
            };
        }

        public virtual async Task<TerminalDto> GetAsync(Guid id)
        {
            return ObjectMapper.Map<Terminal, TerminalDto>(await _terminalRepository.GetAsync(id));
        }

        //[Authorize(POSAuthenticationPermissions.Terminals.Delete)]
        public virtual async Task DeleteAsync(Guid id)
        {
            await _terminalRepository.DeleteAsync(id);
        }

        //[Authorize(POSAuthenticationPermissions.Terminals.Create)]
        //[RemoteService(false)]

        public virtual async Task<TerminalDto> CreateAsync(TerminalCreateDto input)
        {

            var terminal = await _terminalManager.CreateAsync(
            input.ActorId, input.PdvId, input.TerminalBrandId, input.TerminalModelId, input.TerminalOsId, input.TerminalTypeId, input.TerminalCapacityId, input.TerminalStatusId, input.SerialNumber, input.InstallationDate, input.LastActivity, input.BatteryLevel, input.SignalStrength, input.Temperature, input.Uptime, input.LastRebootTime, input.ConfigurationHash, input.Imprint, input.PublicKey, input.ParentActorId, input.MacAddress, input.IpAddress
            );

            return ObjectMapper.Map<Terminal, TerminalDto>(terminal);
        }

        //[Authorize(POSAuthenticationPermissions.Terminals.Edit)]
        public virtual async Task<TerminalDto> UpdateAsync(Guid id, TerminalUpdateDto input)
        {

            var terminal = await _terminalManager.UpdateAsync(
            id,
            input.ActorId, input.PdvId, input.TerminalBrandId, input.TerminalModelId, input.TerminalOsId, input.TerminalTypeId, input.TerminalCapacityId, input.TerminalStatusId, input.SerialNumber, input.InstallationDate, input.LastActivity, input.BatteryLevel, input.SignalStrength, input.Temperature, input.Uptime, input.LastRebootTime, input.ConfigurationHash, input.Imprint, input.PublicKey, input.ParentActorId, input.MacAddress, input.IpAddress
            );

            return ObjectMapper.Map<Terminal, TerminalDto>(terminal);
        }
    }
}