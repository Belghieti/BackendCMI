using Consul;
using Microsoft.Extensions.Options;

namespace CMIBills.Integration.Consul
{
    public class ConsulServiceRegistration : IHostedService
    {
        private readonly IConsulClient _consulClient;
        private readonly ConsulConfig _config;
        private readonly ILogger<ConsulServiceRegistration> _logger;
        private string? _httpServiceId;
        private string? _grpcServiceId;

        public ConsulServiceRegistration(
            IConsulClient consulClient,
            IOptions<ConsulConfig> config,
            ILogger<ConsulServiceRegistration> logger)
        {
            _consulClient = consulClient;
            _config = config.Value;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _httpServiceId = $"{_config.ServiceName}-http-{Guid.NewGuid():N}";
            _grpcServiceId = $"{_config.ServiceName}-grpc-{Guid.NewGuid():N}";

            // Register HTTP endpoint
            await _consulClient.Agent.ServiceRegister(new AgentServiceRegistration
            {
                ID = _httpServiceId,
                Name = _config.ServiceName,
                Address = _config.ServiceHost,
                Port = _config.ServiceHttpPort,
                Tags = new[] { "http", "api" },
                Check = new AgentServiceCheck
                {
                    HTTP = $"http://{_config.ServiceHost}:{_config.ServiceHttpPort}/health-status",
                    Interval = TimeSpan.FromSeconds(_config.HealthCheckIntervalSeconds),
                    Timeout = TimeSpan.FromSeconds(_config.HealthCheckTimeoutSeconds),
                    DeregisterCriticalServiceAfter = TimeSpan.FromMinutes(_config.DeregisterCriticalServiceAfterMinutes)
                }
            }, cancellationToken);

            // Register gRPC endpoint
            await _consulClient.Agent.ServiceRegister(new AgentServiceRegistration
            {
                ID = _grpcServiceId,
                Name = $"{_config.ServiceName}-grpc",
                Address = _config.ServiceHost,
                Port = _config.ServiceGrpcPort,
                Tags = new[] { "grpc" },
                Check = new AgentServiceCheck
                {
                    HTTP = $"http://{_config.ServiceHost}:{_config.ServiceHttpPort}/health-status",
                    Interval = TimeSpan.FromSeconds(_config.HealthCheckIntervalSeconds),
                    Timeout = TimeSpan.FromSeconds(_config.HealthCheckTimeoutSeconds),
                    DeregisterCriticalServiceAfter = TimeSpan.FromMinutes(_config.DeregisterCriticalServiceAfterMinutes)
                }
            }, cancellationToken);

            _logger.LogInformation("Registered with Consul - HTTP: {HttpId}, gRPC: {GrpcId}", _httpServiceId, _grpcServiceId);
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            if (_httpServiceId != null)
                await _consulClient.Agent.ServiceDeregister(_httpServiceId, cancellationToken);

            if (_grpcServiceId != null)
                await _consulClient.Agent.ServiceDeregister(_grpcServiceId, cancellationToken);

            _logger.LogInformation("Deregistered from Consul");
        }
    }
}
