namespace CMIBills.Integration.Consul
{
    public class ConsulConfig
    {
        public string Address { get; set; } = "http://localhost:8500";
        public string ServiceName { get; set; } = string.Empty;
        public string ServiceHost { get; set; } = string.Empty;
        public int ServiceHttpPort { get; set; }
        public int ServiceGrpcPort { get; set; }
        public int HealthCheckIntervalSeconds { get; set; } = 10;
        public int HealthCheckTimeoutSeconds { get; set; } = 5;
        public int DeregisterCriticalServiceAfterMinutes { get; set; } = 1;
    }
}
