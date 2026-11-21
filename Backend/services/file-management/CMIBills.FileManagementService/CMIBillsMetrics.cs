using System.Diagnostics.Metrics;
using Volo.Abp.DependencyInjection;

namespace CMIBills.FileManagementService;

public class CMIBillsMetrics : ISingletonDependency
{
    public const string MeterName = "CMIBills.Api";

    private readonly Counter<long> _helloRequestCounter;

    public CMIBillsMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _helloRequestCounter = meter.CreateCounter<long>("hello_requests.count");
    }

    public void IncrementHelloCounter()
    {
        _helloRequestCounter.Add(1);
    }
}