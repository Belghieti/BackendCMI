using CMIBills.MerchantConfiguration.FormLines;

using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities.Events;
using Volo.Abp.EventBus;

namespace CMIBills.MerchantConfiguration.Forms;

public class FormDeletedEventHandler : ILocalEventHandler<EntityDeletedEventData<Form>>, ITransientDependency
{
    private readonly IFormLineRepository _formLineRepository;

    public FormDeletedEventHandler(IFormLineRepository formLineRepository)
    {
        _formLineRepository = formLineRepository;

    }

    public async Task HandleEventAsync(EntityDeletedEventData<Form> eventData)
    {
        if (eventData.Entity is not ISoftDelete softDeletedEntity)
        {
            return;
        }

        if (!softDeletedEntity.IsDeleted)
        {
            return;
        }

        try
        {
            await _formLineRepository.DeleteManyAsync(await _formLineRepository.GetListByFormIdAsync(eventData.Entity.Id));

        }
        catch
        {
            //...
        }
    }
}