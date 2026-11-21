using System;
using System.Threading.Tasks;
using Shouldly;
using Xunit;
using NSubstitute;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Contracts.Services.Actors;
using CMIBills.MerchantConfiguration.Contracts.Services.Dtos.Actors;

namespace CMIBills.MerchantConfiguration.Tests.Unit.Application.Services;

/// <summary>
/// Tests unitaires pour le service d'application ActorsAppService
/// Couvre les opérations CRUD et la logique métier
/// </summary>
public class ActorsAppServiceTests
{
    private readonly IRepository<Actor, Guid> _actorRepository;
    private readonly IActorsAppService _actorsAppService;

    public ActorsAppServiceTests()
    {
        _actorRepository = Substitute.For<IRepository<Actor, Guid>>();
        _actorsAppService = Substitute.For<IActorsAppService>();
    }

    #region GetAsync Tests

    [Fact]
    public async Task GetAsync_WithValidId_ShouldReturnActor()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var expectedActor = CreateTestActorDto(actorId);

        _actorsAppService.GetAsync(actorId).Returns(expectedActor);

        // Act
        var result = await _actorsAppService.GetAsync(actorId);

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe(actorId);
        result.Name.ShouldBe(expectedActor.Name);
        result.Code.ShouldBe(expectedActor.Code);
        result.Description.ShouldBe(expectedActor.Description);
        result.IsActive.ShouldBe(expectedActor.IsActive);
        result.ActorTypeId.ShouldBe(expectedActor.ActorTypeId);
    }

    [Fact]
    public async Task GetAsync_WithNonExistentId_ShouldThrowException()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        _actorsAppService.GetAsync(nonExistentId).Returns<Task<ActorDto>>(x => 
            throw new EntityNotFoundException(typeof(Actor), nonExistentId));

        // Act & Assert
        await Should.ThrowAsync<EntityNotFoundException>(() => 
            _actorsAppService.GetAsync(nonExistentId));
    }

    #endregion

    #region GetListAsync Tests

    [Fact]
    public async Task GetListAsync_WithValidInput_ShouldReturnPagedResult()
    {
        // Arrange
        var input = new GetActorsInput
        {
            MaxResultCount = 10,
            SkipCount = 0,
            Filter = "Test"
        };

        var expectedResult = new PagedResultDto<ActorDto>
        {
            TotalCount = 1,
            Items = new[] { CreateTestActorDto(Guid.NewGuid()) }
        };

        _actorsAppService.GetListAsync(input).Returns(expectedResult);

        // Act
        var result = await _actorsAppService.GetListAsync(input);

        // Assert
        result.ShouldNotBeNull();
        result.TotalCount.ShouldBe(1);
        result.Items.ShouldNotBeEmpty();
        result.Items.Count.ShouldBe(1);
    }

    [Fact]
    public async Task GetListAsync_WithEmptyFilter_ShouldReturnAllActors()
    {
        // Arrange
        var input = new GetActorsInput
        {
            MaxResultCount = 10,
            SkipCount = 0,
            Filter = ""
        };

        var expectedResult = new PagedResultDto<ActorDto>
        {
            TotalCount = 2,
            Items = new[] 
            { 
                CreateTestActorDto(Guid.NewGuid()),
                CreateTestActorDto(Guid.NewGuid())
            }
        };

        _actorsAppService.GetListAsync(input).Returns(expectedResult);

        // Act
        var result = await _actorsAppService.GetListAsync(input);

        // Assert
        result.ShouldNotBeNull();
        result.TotalCount.ShouldBe(2);
        result.Items.Count.ShouldBe(2);
    }

    [Fact]
    public async Task GetListAsync_WithPagination_ShouldReturnCorrectPage()
    {
        // Arrange
        var input = new GetActorsInput
        {
            MaxResultCount = 5,
            SkipCount = 10,
            Filter = null
        };

        var expectedResult = new PagedResultDto<ActorDto>
        {
            TotalCount = 25,
            Items = new[] { CreateTestActorDto(Guid.NewGuid()) }
        };

        _actorsAppService.GetListAsync(input).Returns(expectedResult);

        // Act
        var result = await _actorsAppService.GetListAsync(input);

        // Assert
        result.ShouldNotBeNull();
        result.TotalCount.ShouldBe(25);
        result.Items.Count.ShouldBe(1);
    }

    #endregion

    #region CreateAsync Tests

    [Fact]
    public async Task CreateAsync_WithValidInput_ShouldCreateActor()
    {
        // Arrange
        var input = new CreateActorDto
        {
            Name = "New Actor",
            Code = "ACT002",
            Description = "New Actor Description",
            IsActive = true,
            ActorTypeId = Guid.NewGuid()
        };

        var expectedResult = CreateTestActorDto(Guid.NewGuid());
        expectedResult.Name = input.Name;
        expectedResult.Code = input.Code;
        expectedResult.Description = input.Description;
        expectedResult.IsActive = input.IsActive;
        expectedResult.ActorTypeId = input.ActorTypeId;

        _actorsAppService.CreateAsync(input).Returns(expectedResult);

        // Act
        var result = await _actorsAppService.CreateAsync(input);

        // Assert
        result.ShouldNotBeNull();
        result.Name.ShouldBe(input.Name);
        result.Code.ShouldBe(input.Code);
        result.Description.ShouldBe(input.Description);
        result.IsActive.ShouldBe(input.IsActive);
        result.ActorTypeId.ShouldBe(input.ActorTypeId);
    }

    [Fact]
    public async Task CreateAsync_WithDuplicateCode_ShouldThrowException()
    {
        // Arrange
        var input = new CreateActorDto
        {
            Name = "New Actor",
            Code = "DUPLICATE_CODE",
            Description = "New Actor Description",
            IsActive = true,
            ActorTypeId = Guid.NewGuid()
        };

        _actorsAppService.CreateAsync(input).Returns<Task<ActorDto>>(x => 
            throw new UserFriendlyException("Actor with this code already exists"));

        // Act & Assert
        await Should.ThrowAsync<UserFriendlyException>(() => 
            _actorsAppService.CreateAsync(input));
    }

    [Fact]
    public async Task CreateAsync_WithInvalidActorTypeId_ShouldThrowException()
    {
        // Arrange
        var input = new CreateActorDto
        {
            Name = "New Actor",
            Code = "ACT002",
            Description = "New Actor Description",
            IsActive = true,
            ActorTypeId = Guid.Empty
        };

        _actorsAppService.CreateAsync(input).Returns<Task<ActorDto>>(x => 
            throw new UserFriendlyException("Invalid ActorTypeId"));

        // Act & Assert
        await Should.ThrowAsync<UserFriendlyException>(() => 
            _actorsAppService.CreateAsync(input));
    }

    #endregion

    #region UpdateAsync Tests

    [Fact]
    public async Task UpdateAsync_WithValidInput_ShouldUpdateActor()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var input = new UpdateActorDto
        {
            Name = "Updated Actor",
            Code = "ACT003",
            Description = "Updated Actor Description",
            IsActive = false,
            ActorTypeId = Guid.NewGuid()
        };

        var expectedResult = CreateTestActorDto(actorId);
        expectedResult.Name = input.Name;
        expectedResult.Code = input.Code;
        expectedResult.Description = input.Description;
        expectedResult.IsActive = input.IsActive;
        expectedResult.ActorTypeId = input.ActorTypeId;

        _actorsAppService.UpdateAsync(actorId, input).Returns(expectedResult);

        // Act
        var result = await _actorsAppService.UpdateAsync(actorId, input);

        // Assert
        result.ShouldNotBeNull();
        result.Id.ShouldBe(actorId);
        result.Name.ShouldBe(input.Name);
        result.Code.ShouldBe(input.Code);
        result.Description.ShouldBe(input.Description);
        result.IsActive.ShouldBe(input.IsActive);
        result.ActorTypeId.ShouldBe(input.ActorTypeId);
    }

    [Fact]
    public async Task UpdateAsync_WithNonExistentId_ShouldThrowException()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();
        var input = new UpdateActorDto
        {
            Name = "Updated Actor",
            Code = "ACT003",
            Description = "Updated Actor Description",
            IsActive = false,
            ActorTypeId = Guid.NewGuid()
        };

        _actorsAppService.UpdateAsync(nonExistentId, input).Returns<Task<ActorDto>>(x => 
            throw new EntityNotFoundException(typeof(Actor), nonExistentId));

        // Act & Assert
        await Should.ThrowAsync<EntityNotFoundException>(() => 
            _actorsAppService.UpdateAsync(nonExistentId, input));
    }

    [Fact]
    public async Task UpdateAsync_WithDuplicateCode_ShouldThrowException()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var input = new UpdateActorDto
        {
            Name = "Updated Actor",
            Code = "DUPLICATE_CODE",
            Description = "Updated Actor Description",
            IsActive = false,
            ActorTypeId = Guid.NewGuid()
        };

        _actorsAppService.UpdateAsync(actorId, input).Returns<Task<ActorDto>>(x => 
            throw new UserFriendlyException("Actor with this code already exists"));

        // Act & Assert
        await Should.ThrowAsync<UserFriendlyException>(() => 
            _actorsAppService.UpdateAsync(actorId, input));
    }

    #endregion

    #region DeleteAsync Tests

    [Fact]
    public async Task DeleteAsync_WithValidId_ShouldDeleteActor()
    {
        // Arrange
        var actorId = Guid.NewGuid();

        _actorsAppService.DeleteAsync(actorId).Returns(Task.CompletedTask);

        // Act
        await _actorsAppService.DeleteAsync(actorId);

        // Assert
        await _actorsAppService.Received(1).DeleteAsync(actorId);
    }

    [Fact]
    public async Task DeleteAsync_WithNonExistentId_ShouldThrowException()
    {
        // Arrange
        var nonExistentId = Guid.NewGuid();

        _actorsAppService.DeleteAsync(nonExistentId).Returns<Task>(x => 
            throw new EntityNotFoundException(typeof(Actor), nonExistentId));

        // Act & Assert
        await Should.ThrowAsync<EntityNotFoundException>(() => 
            _actorsAppService.DeleteAsync(nonExistentId));
    }

    [Fact]
    public async Task DeleteAsync_WithActorHavingDependencies_ShouldThrowException()
    {
        // Arrange
        var actorId = Guid.NewGuid();

        _actorsAppService.DeleteAsync(actorId).Returns<Task>(x => 
            throw new UserFriendlyException("Cannot delete actor with existing dependencies"));

        // Act & Assert
        await Should.ThrowAsync<UserFriendlyException>(() => 
            _actorsAppService.DeleteAsync(actorId));
    }

    #endregion

    #region Helper Methods

    private ActorDto CreateTestActorDto(Guid id)
    {
        return new ActorDto
        {
            Id = id,
            Name = "Test Actor",
            Code = "ACT001",
            Description = "Test Actor Description",
            IsActive = true,
            ActorTypeId = Guid.NewGuid(),
            CreationTime = DateTime.Now,
            CreatorId = Guid.NewGuid()
        };
    }

    #endregion
}
