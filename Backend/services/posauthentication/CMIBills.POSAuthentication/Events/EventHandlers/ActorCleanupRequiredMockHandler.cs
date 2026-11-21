//using CMIBills.Shared.Etos.MerchantConfigs;
//using Volo.Abp.DependencyInjection;
//using Volo.Abp.EventBus.Distributed;

//namespace CMIBills.POSAuthentication.Events.EventHandlers
//{
//    public class ActorCleanupRequiredMockHandler :
//    IDistributedEventHandler<ActorCleanupRequiredEvent>,
//    ITransientDependency
//    {
//        private readonly ILogger<ActorCleanupRequiredMockHandler> _logger;

//        public ActorCleanupRequiredMockHandler(
//            ILogger<ActorCleanupRequiredMockHandler> logger)
//        {
//            _logger = logger;
//        }

//        public async Task HandleEventAsync(ActorCleanupRequiredEvent eventData)
//        {
//            _logger.LogInformation(
//                "🔥 MOCK HANDLER TRIGGERED for ActorId={ActorId}, Reason={Reason}",
//                eventData.ActorId,
//                eventData.Reason);
//        }
//    }

//}
