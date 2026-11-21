using Consul;

namespace CMIBills.Integration.Consul
{
    public class ConsulLoadBalancer
    {
        private readonly IConsulClient _consulClient;
        private readonly ILogger<ConsulLoadBalancer> _logger;
        private readonly Dictionary<string, int> _roundRobinCounters = new();
        private readonly SemaphoreSlim _lock = new(1, 1);

        public ConsulLoadBalancer(IConsulClient consulClient, ILogger<ConsulLoadBalancer> logger)
        {
            _consulClient = consulClient;
            _logger = logger;
        }

        public async Task<string?> GetServiceUrlAsync(string serviceName, bool useGrpc = false)
        {
            try
            {
                var lookupName = useGrpc ? $"{serviceName}-grpc" : serviceName;
                var services = await _consulClient.Health.Service(lookupName, tag: null, passingOnly: true);

                if (services?.Response == null || services.Response.Length == 0)
                {
                    _logger.LogWarning("No healthy instances found for {ServiceName}", lookupName);
                    return null;
                }

                // Round-robin selection
                var selectedService = await GetNextInstanceRoundRobin(lookupName, services.Response);
                var url = $"http://{selectedService.Service.Address}:{selectedService.Service.Port}";

                _logger.LogDebug("Selected {ServiceName} instance: {Url}", lookupName, url);
                return url;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting service URL for {ServiceName}", serviceName);
                return null;
            }
        }

        private async Task<ServiceEntry> GetNextInstanceRoundRobin(string serviceName, ServiceEntry[] instances)
        {
            await _lock.WaitAsync();
            try
            {
                if (!_roundRobinCounters.ContainsKey(serviceName))
                    _roundRobinCounters[serviceName] = 0;

                var index = _roundRobinCounters[serviceName] % instances.Length;
                _roundRobinCounters[serviceName]++;

                return instances[index];
            }
            finally
            {
                _lock.Release();
            }
        }
    }
}
