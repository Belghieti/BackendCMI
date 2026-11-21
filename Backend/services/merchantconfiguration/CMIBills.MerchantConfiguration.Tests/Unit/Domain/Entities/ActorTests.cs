using System;
using Shouldly;
using Xunit;
using CMIBills.MerchantConfiguration.Actors;
using Volo.Abp;

namespace CMIBills.MerchantConfiguration.Tests.Unit.Domain.Entities;

/// <summary>
/// Tests unitaires pour l'entité Actor
/// Couvre la logique métier, validation et comportements de l'entité
/// </summary>
public class ActorTests
{
    private readonly Guid _testActorTypeId = Guid.NewGuid();
    private readonly Guid _testTenantId = Guid.NewGuid();

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateActor()
    {
        // Arrange
        var id = Guid.NewGuid();
        var name = "Test Actor";
        var code = "ACT001";
        var description = "Test Actor Description";
        var isActive = true;

        // Act
        var actor = new TestActor(id, name, code, description, isActive, _testActorTypeId);

        // Assert
        actor.Id.ShouldBe(id);
        actor.Name.ShouldBe(name);
        actor.Code.ShouldBe(code);
        actor.Description.ShouldBe(description);
        actor.IsActive.ShouldBe(isActive);
        actor.ActorTypeId.ShouldBe(_testActorTypeId);
    }

    [Fact]
    public void Constructor_WithNullName_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        string name = null!;
        var code = "ACT001";
        var description = "Test Actor Description";
        var isActive = true;

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => 
            new TestActor(id, name, code, description, isActive, _testActorTypeId));
    }

    [Fact]
    public void Constructor_WithEmptyName_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var name = "";
        var code = "ACT001";
        var description = "Test Actor Description";
        var isActive = true;

        // Act & Assert
        Should.Throw<ArgumentException>(() => 
            new TestActor(id, name, code, description, isActive, _testActorTypeId));
    }

    [Fact]
    public void Constructor_WithNullCode_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var name = "Test Actor";
        string code = null!;
        var description = "Test Actor Description";
        var isActive = true;

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => 
            new TestActor(id, name, code, description, isActive, _testActorTypeId));
    }

    [Fact]
    public void Constructor_WithNullDescription_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var name = "Test Actor";
        var code = "ACT001";
        string description = null!;
        var isActive = true;

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => 
            new TestActor(id, name, code, description, isActive, _testActorTypeId));
    }

    [Fact]
    public void Constructor_WithTooLongName_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var name = new string('A', ActorConsts.NameMaxLength + 1);
        var code = "ACT001";
        var description = "Test Actor Description";
        var isActive = true;

        // Act & Assert
        Should.Throw<ArgumentException>(() => 
            new TestActor(id, name, code, description, isActive, _testActorTypeId));
    }

    [Fact]
    public void Constructor_WithTooLongCode_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var name = "Test Actor";
        var code = new string('A', ActorConsts.CodeMaxLength + 1);
        var description = "Test Actor Description";
        var isActive = true;

        // Act & Assert
        Should.Throw<ArgumentException>(() => 
            new TestActor(id, name, code, description, isActive, _testActorTypeId));
    }

    #endregion

    #region Business Logic Tests

    [Fact]
    public void Activate_ShouldSetIsActiveToTrue()
    {
        // Arrange
        var actor = CreateTestActor();
        actor.IsActive = false;

        // Act
        actor.IsActive = true;

        // Assert
        actor.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void Deactivate_ShouldSetIsActiveToFalse()
    {
        // Arrange
        var actor = CreateTestActor();
        actor.IsActive = true;

        // Act
        actor.IsActive = false;

        // Assert
        actor.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void UpdateName_WithValidName_ShouldUpdateName()
    {
        // Arrange
        var actor = CreateTestActor();
        var newName = "Updated Actor Name";

        // Act
        actor.Name = newName;

        // Assert
        actor.Name.ShouldBe(newName);
    }

    [Fact]
    public void UpdateCode_WithValidCode_ShouldUpdateCode()
    {
        // Arrange
        var actor = CreateTestActor();
        var newCode = "ACT002";

        // Act
        actor.Code = newCode;

        // Assert
        actor.Code.ShouldBe(newCode);
    }

    [Fact]
    public void UpdateDescription_WithValidDescription_ShouldUpdateDescription()
    {
        // Arrange
        var actor = CreateTestActor();
        var newDescription = "Updated Actor Description";

        // Act
        actor.Description = newDescription;

        // Assert
        actor.Description.ShouldBe(newDescription);
    }

    #endregion

    #region Multi-Tenancy Tests

    [Fact]
    public void SetTenantId_ShouldSetTenantId()
    {
        // Arrange
        var actor = CreateTestActor();

        // Act
        actor.TenantId = _testTenantId;

        // Assert
        actor.TenantId.ShouldBe(_testTenantId);
    }

    [Fact]
    public void ClearTenantId_ShouldSetTenantIdToNull()
    {
        // Arrange
        var actor = CreateTestActor();
        actor.TenantId = _testTenantId;

        // Act
        actor.TenantId = null;

        // Assert
        actor.TenantId.ShouldBeNull();
    }

    #endregion

    #region Audit Tests

    [Fact]
    public void Actor_ShouldInheritAuditProperties()
    {
        // Arrange & Act
        var actor = CreateTestActor();

        // Assert
        actor.ShouldBeAssignableTo<FullAuditedAggregateRoot<Guid>>();
        actor.CreationTime.ShouldNotBe(default);
        actor.CreatorId.ShouldNotBeNull();
    }

    #endregion

    #region Helper Methods

    private TestActor CreateTestActor()
    {
        return new TestActor(
            Guid.NewGuid(),
            "Test Actor",
            "ACT001",
            "Test Actor Description",
            true,
            _testActorTypeId
        );
    }

    #endregion

    #region Test Helper Class

    /// <summary>
    /// Classe de test pour accéder aux membres protégés d'ActorBase
    /// </summary>
    private class TestActor : ActorBase
    {
        public TestActor(Guid id, string name, string code, string description, bool isActive, Guid actorTypeId)
            : base(id, name, code, description, isActive, actorTypeId)
        {
        }
    }

    #endregion
}
