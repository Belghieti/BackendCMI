using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Contracts.Services.Dtos.Actors;
using System.Text.Json;
using System.Linq;

namespace CMIBills.MerchantConfiguration.Tests.Performance;

/// <summary>
/// Tests de performance et de charge pour le service Merchant Configuration
/// Couvre les tests de charge, stress et performance des API
/// </summary>
public class LoadTests : MerchantConfigurationIntegrationTestBase
{
    private readonly IRepository<Actor, Guid> _actorRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public LoadTests()
    {
        _actorRepository = GetRequiredService<IRepository<Actor, Guid>>();
        _unitOfWorkManager = GetRequiredService<IUnitOfWorkManager>();
    }

    #region Load Tests

    [Fact]
    public async Task CreateActors_ConcurrentRequests_ShouldHandleLoad()
    {
        // Arrange
        var concurrentRequests = 50;
        var tasks = new List<Task<HttpResponseMessage>>();

        // Act
        var stopwatch = Stopwatch.StartNew();
        
        for (int i = 0; i < concurrentRequests; i++)
        {
            var createDto = new CreateActorDto
            {
                Name = $"Load Test Actor {i:D3}",
                Code = $"LOAD{i:D3}",
                Description = $"Load Test Actor {i:D3} Description",
                IsActive = true,
                ActorTypeId = Guid.NewGuid()
            };

            var json = JsonSerializer.Serialize(createDto);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            tasks.Add(Client.PostAsync("/api/merchant-configuration/actors", content));
        }

        var responses = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        responses.Length.ShouldBe(concurrentRequests);
        responses.ShouldAllBe(r => r.IsSuccessStatusCode);
        
        var averageResponseTime = stopwatch.ElapsedMilliseconds / (double)concurrentRequests;
        averageResponseTime.ShouldBeLessThan(1000); // Average response time should be less than 1 second
    }

    [Fact]
    public async Task GetActors_ConcurrentRequests_ShouldHandleLoad()
    {
        // Arrange
        await CreateTestActorsAsync(100); // Pre-populate with test data
        var concurrentRequests = 100;
        var tasks = new List<Task<HttpResponseMessage>>();

        // Act
        var stopwatch = Stopwatch.StartNew();
        
        for (int i = 0; i < concurrentRequests; i++)
        {
            tasks.Add(Client.GetAsync("/api/merchant-configuration/actors"));
        }

        var responses = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        responses.Length.ShouldBe(concurrentRequests);
        responses.ShouldAllBe(r => r.IsSuccessStatusCode);
        
        var averageResponseTime = stopwatch.ElapsedMilliseconds / (double)concurrentRequests;
        averageResponseTime.ShouldBeLessThan(500); // Average response time should be less than 500ms
    }

    [Fact]
    public async Task UpdateActors_ConcurrentRequests_ShouldHandleLoad()
    {
        // Arrange
        var actors = await CreateTestActorsAsync(50);
        var concurrentRequests = 50;
        var tasks = new List<Task<HttpResponseMessage>>();

        // Act
        var stopwatch = Stopwatch.StartNew();
        
        for (int i = 0; i < concurrentRequests; i++)
        {
            var actor = actors[i];
            var updateDto = new UpdateActorDto
            {
                Name = $"Updated Actor {i:D3}",
                Code = actor.Code,
                Description = $"Updated Actor {i:D3} Description",
                IsActive = true,
                ActorTypeId = actor.ActorTypeId
            };

            var json = JsonSerializer.Serialize(updateDto);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            tasks.Add(Client.PutAsync($"/api/merchant-configuration/actors/{actor.Id}", content));
        }

        var responses = await Task.WhenAll(tasks);
        stopwatch.Stop();

        // Assert
        responses.Length.ShouldBe(concurrentRequests);
        responses.ShouldAllBe(r => r.IsSuccessStatusCode);
        
        var averageResponseTime = stopwatch.ElapsedMilliseconds / (double)concurrentRequests;
        averageResponseTime.ShouldBeLessThan(800); // Average response time should be less than 800ms
    }

    #endregion

    #region Stress Tests

    [Fact]
    public async Task StressTest_CreateActors_ShouldMaintainPerformance()
    {
        // Arrange
        var stressLevels = new[] { 10, 50, 100, 200 };
        var results = new Dictionary<int, double>();

        foreach (var level in stressLevels)
        {
            // Act
            var stopwatch = Stopwatch.StartNew();
            await CreateActorsConcurrently(level);
            stopwatch.Stop();

            var averageResponseTime = stopwatch.ElapsedMilliseconds / (double)level;
            results[level] = averageResponseTime;
        }

        // Assert
        foreach (var result in results)
        {
            result.Value.ShouldBeLessThan(2000); // Should not exceed 2 seconds per request
        }

        // Performance should not degrade significantly with increased load
        var performanceRatio = results[200] / results[10];
        performanceRatio.ShouldBeLessThan(3); // Should not be more than 3x slower
    }

    [Fact]
    public async Task StressTest_MixedOperations_ShouldMaintainPerformance()
    {
        // Arrange
        var operations = new List<Task<HttpResponseMessage>>();
        var actorIds = new List<Guid>();

        // Act
        var stopwatch = Stopwatch.StartNew();

        // Mix of create, read, update operations
        for (int i = 0; i < 50; i++)
        {
            // Create operations
            var createDto = new CreateActorDto
            {
                Name = $"Stress Test Actor {i:D3}",
                Code = $"STRESS{i:D3}",
                Description = $"Stress Test Actor {i:D3} Description",
                IsActive = true,
                ActorTypeId = Guid.NewGuid()
            };

            var json = JsonSerializer.Serialize(createDto);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            operations.Add(Client.PostAsync("/api/merchant-configuration/actors", content));
        }

        // Read operations
        for (int i = 0; i < 30; i++)
        {
            operations.Add(Client.GetAsync("/api/merchant-configuration/actors"));
        }

        var responses = await Task.WhenAll(operations);
        stopwatch.Stop();

        // Assert
        responses.Length.ShouldBe(80);
        responses.ShouldAllBe(r => r.IsSuccessStatusCode);
        
        var averageResponseTime = stopwatch.ElapsedMilliseconds / (double)responses.Length;
        averageResponseTime.ShouldBeLessThan(1000); // Average response time should be less than 1 second
    }

    #endregion

    #region Memory Tests

    [Fact]
    public async Task MemoryTest_CreateLargeDataset_ShouldNotCauseMemoryLeaks()
    {
        // Arrange
        var initialMemory = GC.GetTotalMemory(true);
        var largeDatasetSize = 1000;

        // Act
        await CreateActorsConcurrently(largeDatasetSize);

        // Force garbage collection
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var finalMemory = GC.GetTotalMemory(false);
        var memoryIncrease = finalMemory - initialMemory;

        // Assert
        memoryIncrease.ShouldBeLessThan(50 * 1024 * 1024); // Should not increase by more than 50MB
    }

    [Fact]
    public async Task MemoryTest_RepeatedOperations_ShouldNotCauseMemoryLeaks()
    {
        // Arrange
        var initialMemory = GC.GetTotalMemory(true);
        var iterations = 10;
        var batchSize = 100;

        // Act
        for (int i = 0; i < iterations; i++)
        {
            await CreateActorsConcurrently(batchSize);
            
            // Force garbage collection every few iterations
            if (i % 3 == 0)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }

        // Final garbage collection
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var finalMemory = GC.GetTotalMemory(false);
        var memoryIncrease = finalMemory - initialMemory;

        // Assert
        memoryIncrease.ShouldBeLessThan(100 * 1024 * 1024); // Should not increase by more than 100MB
    }

    #endregion

    #region Response Time Tests

    [Fact]
    public async Task ResponseTimeTest_GetActors_ShouldMeetSLA()
    {
        // Arrange
        await CreateTestActorsAsync(1000); // Large dataset

        // Act
        var stopwatch = Stopwatch.StartNew();
        var response = await Client.GetAsync("/api/merchant-configuration/actors");
        stopwatch.Stop();

        // Assert
        response.IsSuccessStatusCode.ShouldBeTrue();
        stopwatch.ElapsedMilliseconds.ShouldBeLessThan(150); // Should respond within 150ms (SLA)
    }

    [Fact]
    public async Task ResponseTimeTest_CreateActor_ShouldMeetSLA()
    {
        // Arrange
        var createDto = new CreateActorDto
        {
            Name = "SLA Test Actor",
            Code = "SLA001",
            Description = "SLA Test Actor Description",
            IsActive = true,
            ActorTypeId = Guid.NewGuid()
        };

        var json = JsonSerializer.Serialize(createDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var stopwatch = Stopwatch.StartNew();
        var response = await Client.PostAsync("/api/merchant-configuration/actors", content);
        stopwatch.Stop();

        // Assert
        response.IsSuccessStatusCode.ShouldBeTrue();
        stopwatch.ElapsedMilliseconds.ShouldBeLessThan(200); // Should respond within 200ms (SLA)
    }

    [Fact]
    public async Task ResponseTimeTest_UpdateActor_ShouldMeetSLA()
    {
        // Arrange
        var actor = await CreateTestActorAsync("SLA Test Actor", "SLA001");
        var updateDto = new UpdateActorDto
        {
            Name = "Updated SLA Test Actor",
            Code = actor.Code,
            Description = "Updated SLA Test Actor Description",
            IsActive = true,
            ActorTypeId = actor.ActorTypeId
        };

        var json = JsonSerializer.Serialize(updateDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var stopwatch = Stopwatch.StartNew();
        var response = await Client.PutAsync($"/api/merchant-configuration/actors/{actor.Id}", content);
        stopwatch.Stop();

        // Assert
        response.IsSuccessStatusCode.ShouldBeTrue();
        stopwatch.ElapsedMilliseconds.ShouldBeLessThan(200); // Should respond within 200ms (SLA)
    }

    #endregion

    #region Throughput Tests

    [Fact]
    public async Task ThroughputTest_CreateActors_ShouldMeetTarget()
    {
        // Arrange
        var targetThroughput = 100; // requests per second
        var testDuration = TimeSpan.FromSeconds(10);
        var startTime = DateTime.UtcNow;
        var requestCount = 0;

        // Act
        while (DateTime.UtcNow - startTime < testDuration)
        {
            var createDto = new CreateActorDto
            {
                Name = $"Throughput Test Actor {requestCount:D6}",
                Code = $"THRU{requestCount:D6}",
                Description = $"Throughput Test Actor {requestCount:D6} Description",
                IsActive = true,
                ActorTypeId = Guid.NewGuid()
            };

            var json = JsonSerializer.Serialize(createDto);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await Client.PostAsync("/api/merchant-configuration/actors", content);
            response.IsSuccessStatusCode.ShouldBeTrue();
            
            requestCount++;
        }

        var actualDuration = DateTime.UtcNow - startTime;
        var actualThroughput = requestCount / actualDuration.TotalSeconds;

        // Assert
        actualThroughput.ShouldBeGreaterThanOrEqualTo(targetThroughput * 0.8); // Should achieve at least 80% of target
    }

    #endregion

    #region Helper Methods

    private async Task CreateActorsConcurrently(int count)
    {
        var tasks = new List<Task<HttpResponseMessage>>();

        for (int i = 0; i < count; i++)
        {
            var createDto = new CreateActorDto
            {
                Name = $"Concurrent Actor {i:D6}",
                Code = $"CONC{i:D6}",
                Description = $"Concurrent Actor {i:D6} Description",
                IsActive = true,
                ActorTypeId = Guid.NewGuid()
            };

            var json = JsonSerializer.Serialize(createDto);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            tasks.Add(Client.PostAsync("/api/merchant-configuration/actors", content));
        }

        var responses = await Task.WhenAll(tasks);
        responses.ShouldAllBe(r => r.IsSuccessStatusCode);
    }

    private async Task<List<ActorDto>> CreateTestActorsAsync(int count)
    {
        var actors = new List<ActorDto>();

        for (int i = 0; i < count; i++)
        {
            var actor = await CreateTestActorAsync($"Test Actor {i:D6}", $"TEST{i:D6}");
            actors.Add(actor);
        }

        return actors;
    }

    private async Task<ActorDto> CreateTestActorAsync(string name, string code)
    {
        var createDto = new CreateActorDto
        {
            Name = name,
            Code = code,
            Description = $"{name} Description",
            IsActive = true,
            ActorTypeId = Guid.NewGuid()
        };

        var json = JsonSerializer.Serialize(createDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await Client.PostAsync("/api/merchant-configuration/actors", content);
        response.IsSuccessStatusCode.ShouldBeTrue();

        var responseContent = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<ActorDto>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        })!;
    }

    #endregion
}
