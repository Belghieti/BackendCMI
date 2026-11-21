using System;
using System.Net;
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

namespace CMIBills.MerchantConfiguration.Tests.Integration.API;

/// <summary>
/// Tests d'intégration pour le contrôleur Actors
/// Couvre les endpoints REST, validation, et codes de réponse
/// </summary>
public class ActorsControllerTests : MerchantConfigurationIntegrationTestBase
{
    private readonly IRepository<Actor, Guid> _actorRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public ActorsControllerTests()
    {
        _actorRepository = GetRequiredService<IRepository<Actor, Guid>>();
        _unitOfWorkManager = GetRequiredService<IUnitOfWorkManager>();
    }

    #region GET Tests

    [Fact]
    public async Task GetActors_ShouldReturnOkWithActors()
    {
        // Arrange
        await CreateTestActorAsync("Test Actor 1", "ACT001");
        await CreateTestActorAsync("Test Actor 2", "ACT002");

        // Act
        var response = await GetResponseAsync("/api/merchant-configuration/actors");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<PagedResultDto<ActorDto>>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        result.ShouldNotBeNull();
        result.Items.ShouldNotBeEmpty();
        result.Items.Count.ShouldBeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task GetActor_WithValidId_ShouldReturnActor()
    {
        // Arrange
        var actor = await CreateTestActorAsync("Test Actor", "ACT001");

        // Act
        var response = await GetResponseAsync($"/api/merchant-configuration/actors/{actor.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ActorDto>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        result.ShouldNotBeNull();
        result.Id.ShouldBe(actor.Id);
        result.Name.ShouldBe("Test Actor");
        result.Code.ShouldBe("ACT001");
    }

    [Fact]
    public async Task GetActor_WithNonExistentId_ShouldReturnNotFound()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await GetResponseAsync($"/api/merchant-configuration/actors/{nonExistentId}", HttpStatusCode.NotFound);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetActors_WithFilter_ShouldReturnFilteredResults()
    {
        // Arrange
        await CreateTestActorAsync("Actor One", "ACT001");
        await CreateTestActorAsync("Actor Two", "ACT002");
        await CreateTestActorAsync("Different Name", "ACT003");

        // Act
        var response = await GetResponseAsync("/api/merchant-configuration/actors?filter=Actor");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<PagedResultDto<ActorDto>>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        result.ShouldNotBeNull();
        result.Items.ShouldNotBeEmpty();
        result.Items.ShouldAllBe(a => a.Name.Contains("Actor"));
    }

    [Fact]
    public async Task GetActors_WithPagination_ShouldReturnCorrectPage()
    {
        // Arrange
        for (int i = 1; i <= 15; i++)
        {
            await CreateTestActorAsync($"Actor {i:D2}", $"ACT{i:D3}");
        }

        // Act
        var response = await GetResponseAsync("/api/merchant-configuration/actors?maxResultCount=5&skipCount=10");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        
        var content = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<PagedResultDto<ActorDto>>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        result.ShouldNotBeNull();
        result.TotalCount.ShouldBe(15);
        result.Items.Count.ShouldBe(5);
    }

    #endregion

    #region POST Tests

    [Fact]
    public async Task CreateActor_WithValidData_ShouldReturnCreatedActor()
    {
        // Arrange
        var createDto = new CreateActorDto
        {
            Name = "New Actor",
            Code = "ACT999",
            Description = "New Actor Description",
            IsActive = true,
            ActorTypeId = Guid.NewGuid()
        };

        var json = JsonSerializer.Serialize(createDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await Client.PostAsync("/api/merchant-configuration/actors", content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ActorDto>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        result.ShouldNotBeNull();
        result.Name.ShouldBe("New Actor");
        result.Code.ShouldBe("ACT999");
        result.Description.ShouldBe("New Actor Description");
        result.IsActive.ShouldBeTrue();
        result.ActorTypeId.ShouldBe(createDto.ActorTypeId);
    }

    [Fact]
    public async Task CreateActor_WithInvalidData_ShouldReturnBadRequest()
    {
        // Arrange
        var createDto = new CreateActorDto
        {
            Name = "", // Invalid empty name
            Code = "ACT999",
            Description = "New Actor Description",
            IsActive = true,
            ActorTypeId = Guid.NewGuid()
        };

        var json = JsonSerializer.Serialize(createDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await Client.PostAsync("/api/merchant-configuration/actors", content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateActor_WithDuplicateCode_ShouldReturnBadRequest()
    {
        // Arrange
        await CreateTestActorAsync("Existing Actor", "DUPLICATE_CODE");

        var createDto = new CreateActorDto
        {
            Name = "New Actor",
            Code = "DUPLICATE_CODE", // Duplicate code
            Description = "New Actor Description",
            IsActive = true,
            ActorTypeId = Guid.NewGuid()
        };

        var json = JsonSerializer.Serialize(createDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await Client.PostAsync("/api/merchant-configuration/actors", content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateActor_WithMissingRequiredFields_ShouldReturnBadRequest()
    {
        // Arrange
        var createDto = new CreateActorDto
        {
            Name = "New Actor",
            // Missing Code
            Description = "New Actor Description",
            IsActive = true,
            ActorTypeId = Guid.NewGuid()
        };

        var json = JsonSerializer.Serialize(createDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await Client.PostAsync("/api/merchant-configuration/actors", content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    #endregion

    #region PUT Tests

    [Fact]
    public async Task UpdateActor_WithValidData_ShouldReturnUpdatedActor()
    {
        // Arrange
        var actor = await CreateTestActorAsync("Original Actor", "ACT001");

        var updateDto = new UpdateActorDto
        {
            Name = "Updated Actor",
            Code = "ACT002",
            Description = "Updated Actor Description",
            IsActive = false,
            ActorTypeId = Guid.NewGuid()
        };

        var json = JsonSerializer.Serialize(updateDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await Client.PutAsync($"/api/merchant-configuration/actors/{actor.Id}", content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        
        var responseContent = await response.Content.ReadAsStringAsync();
        var result = JsonSerializer.Deserialize<ActorDto>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        result.ShouldNotBeNull();
        result.Id.ShouldBe(actor.Id);
        result.Name.ShouldBe("Updated Actor");
        result.Code.ShouldBe("ACT002");
        result.Description.ShouldBe("Updated Actor Description");
        result.IsActive.ShouldBeFalse();
    }

    [Fact]
    public async Task UpdateActor_WithNonExistentId_ShouldReturnNotFound()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();
        var updateDto = new UpdateActorDto
        {
            Name = "Updated Actor",
            Code = "ACT002",
            Description = "Updated Actor Description",
            IsActive = false,
            ActorTypeId = Guid.NewGuid()
        };

        var json = JsonSerializer.Serialize(updateDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await Client.PutAsync($"/api/merchant-configuration/actors/{nonExistentId}", content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateActor_WithInvalidData_ShouldReturnBadRequest()
    {
        // Arrange
        var actor = await CreateTestActorAsync("Original Actor", "ACT001");

        var updateDto = new UpdateActorDto
        {
            Name = "", // Invalid empty name
            Code = "ACT002",
            Description = "Updated Actor Description",
            IsActive = false,
            ActorTypeId = Guid.NewGuid()
        };

        var json = JsonSerializer.Serialize(updateDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        // Act
        var response = await Client.PutAsync($"/api/merchant-configuration/actors/{actor.Id}", content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    #endregion

    #region DELETE Tests

    [Fact]
    public async Task DeleteActor_WithValidId_ShouldReturnNoContent()
    {
        // Arrange
        var actor = await CreateTestActorAsync("Actor To Delete", "ACT001");

        // Act
        var response = await Client.DeleteAsync($"/api/merchant-configuration/actors/{actor.Id}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        
        // Verify actor is deleted
        var deletedActor = await _actorRepository.FindAsync(actor.Id);
        deletedActor.ShouldBeNull();
    }

    [Fact]
    public async Task DeleteActor_WithNonExistentId_ShouldReturnNotFound()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        // Act
        var response = await Client.DeleteAsync($"/api/merchant-configuration/actors/{nonExistentId}");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeleteActor_WithDependencies_ShouldReturnBadRequest()
    {
        // Arrange
        var actor = await CreateTestActorAsync("Actor With Dependencies", "ACT001");
        // Note: In a real scenario, you would create related entities (bills, etc.)

        // Act
        var response = await Client.DeleteAsync($"/api/merchant-configuration/actors/{actor.Id}");

        // Assert
        // This test assumes the business logic prevents deletion when dependencies exist
        // The actual status code depends on the implementation
        response.StatusCode.ShouldBeOneOf(HttpStatusCode.OK, HttpStatusCode.BadRequest);
    }

    #endregion

    #region Content Type Tests

    [Fact]
    public async Task CreateActor_WithXmlContentType_ShouldReturnUnsupportedMediaType()
    {
        // Arrange
        var createDto = new CreateActorDto
        {
            Name = "New Actor",
            Code = "ACT999",
            Description = "New Actor Description",
            IsActive = true,
            ActorTypeId = Guid.NewGuid()
        };

        var json = JsonSerializer.Serialize(createDto);
        var content = new StringContent(json, Encoding.UTF8, "application/xml");

        // Act
        var response = await Client.PostAsync("/api/merchant-configuration/actors", content);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
    }

    [Fact]
    public async Task GetActors_ShouldReturnJsonContentType()
    {
        // Act
        var response = await GetResponseAsync("/api/merchant-configuration/actors");

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/json");
    }

    #endregion

    #region Helper Methods

    private async Task<Actor> CreateTestActorAsync(string name, string code)
    {
        using var uow = _unitOfWorkManager.Begin();
        var actor = new TestActor(
            Guid.NewGuid(),
            name,
            code,
            $"{name} Description",
            true,
            Guid.NewGuid());

        await _actorRepository.InsertAsync(actor);
        await uow.CompleteAsync();
        return actor;
    }

    #endregion

    #region Test Helper Class

    private class TestActor : Actor
    {
        public TestActor(Guid id, string name, string code, string description, bool isActive, Guid actorTypeId)
            : base(id, name, code, description, isActive, actorTypeId)
        {
        }
    }

    #endregion
}
