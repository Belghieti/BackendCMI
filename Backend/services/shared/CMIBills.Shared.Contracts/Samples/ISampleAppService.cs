using System.Threading.Tasks;
using Volo.Abp.Application.Services;

namespace CMIBills.Shared.Samples;

public interface ISampleAppService : IApplicationService
{
    Task<SampleDto> GetAsync();

    Task<SampleDto> GetAuthorizedAsync();
}
