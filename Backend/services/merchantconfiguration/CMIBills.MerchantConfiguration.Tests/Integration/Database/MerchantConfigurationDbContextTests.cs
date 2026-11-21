using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.Uow;
using CMIBills.MerchantConfiguration.Data;
using CMIBills.MerchantConfiguration.Actors;
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.MerchantConfiguration.PointsOfServices;

namespace CMIBills.MerchantConfiguration.Tests.Integration.Database;

/// <summary>
/// Tests d'intégration pour le DbContext
/// Couvre les opérations de base de données, migrations et relations
/// </summary>
public class MerchantConfigurationDbContextTests : MerchantConfigurationIntegrationTestBase
{
    private readonly MerchantConfigurationDbContext _dbContext;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public MerchantConfigurationDbContextTests()
    {
        _dbContext = GetRequiredService<MerchantConfigurationDbContext>();
        _unitOfWorkManager = GetRequiredService<IUnitOfWorkManager>();
    }

    #region Database Connection Tests

    [Fact]
    public async Task Database_ShouldBeAccessible()
    {
        // Act
        var canConnect = await _dbContext.Database.CanConnectAsync();

        // Assert
        canConnect.ShouldBeTrue();
    }

    [Fact]
    public async Task Database_ShouldHaveCorrectProvider()
    {
        // Act
        var provider = _dbContext.Database.ProviderName;

        // Assert
        provider.ShouldBe("Microsoft.EntityFrameworkCore.Sqlite");
    }

    #endregion

    #region Entity Creation Tests

    [Fact]
    public async Task CreateActor_ShouldPersistToDatabase()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var actorTypeId = Guid.NewGuid();
        var actor = new TestActor(
            actorId,
            "Test Actor",
            "ACT001",
            "Test Actor Description",
            true,
            actorTypeId);

        // Act
        using var uow = _unitOfWorkManager.Begin();
        _dbContext.Actors.Add(actor);
        await _dbContext.SaveChangesAsync();
        await uow.CompleteAsync();

        // Assert
        var savedActor = await _dbContext.Actors.FindAsync(actorId);
        savedActor.ShouldNotBeNull();
        savedActor.Name.ShouldBe("Test Actor");
        savedActor.Code.ShouldBe("ACT001");
        savedActor.Description.ShouldBe("Test Actor Description");
        savedActor.IsActive.ShouldBeTrue();
        savedActor.ActorTypeId.ShouldBe(actorTypeId);
    }

    [Fact]
    public async Task CreateBiller_ShouldPersistToDatabase()
    {
        // Arrange
        var billerId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var biller = new TestBiller(
            billerId,
            actorId,
            "Retail",
            "123456789",
            "1234567890",
            "Test Bank",
            "FR1420041010050500013M02606",
            "BNPAFRPPXXX",
            10000m,
            30,
            DateTime.Now,
            DateTime.Now.AddYears(1),
            2.5m,
            "Low",
            "Verified",
            "FAT001",
            null);

        // Act
        using var uow = _unitOfWorkManager.Begin();
        _dbContext.Billers.Add(biller);
        await _dbContext.SaveChangesAsync();
        await uow.CompleteAsync();

        // Assert
        var savedBiller = await _dbContext.Billers.FindAsync(billerId);
        savedBiller.ShouldNotBeNull();
        savedBiller.ActorId.ShouldBe(actorId);
        savedBiller.BusinessType.ShouldBe("Retail");
        savedBiller.VatNumber.ShouldBe("123456789");
        savedBiller.CreditLimit.ShouldBe(10000m);
        savedBiller.CommissionRate.ShouldBe(2.5m);
    }

    [Fact]
    public async Task CreateBill_ShouldPersistToDatabase()
    {
        // Arrange
        var billId = Guid.NewGuid();
        var billerId = Guid.NewGuid();
        var bill = new TestBill(
            billId,
            billerId,
            "BILL001",
            "EXT001",
            "Test Bill",
            DateTime.Now,
            true,
            "Test Bill Description",
            "Utilities",
            "EUR",
            "High",
            "Pending",
            "FT001",
            "Test notes");

        // Act
        using var uow = _unitOfWorkManager.Begin();
        _dbContext.Bills.Add(bill);
        await _dbContext.SaveChangesAsync();
        await uow.CompleteAsync();

        // Assert
        var savedBill = await _dbContext.Bills.FindAsync(billId);
        savedBill.ShouldNotBeNull();
        savedBill.BillerId.ShouldBe(billerId);
        savedBill.Reference.ShouldBe("BILL001");
        savedBill.ExternalReference.ShouldBe("EXT001");
        savedBill.Name.ShouldBe("Test Bill");
        savedBill.Description.ShouldBe("Test Bill Description");
        savedBill.Category.ShouldBe("Utilities");
        savedBill.Currency.ShouldBe("EUR");
        savedBill.Priority.ShouldBe("High");
        savedBill.Status.ShouldBe("Pending");
    }

    #endregion

    #region Query Tests

    [Fact]
    public async Task QueryActors_WithFilter_ShouldReturnFilteredResults()
    {
        // Arrange
        var actor1 = new TestActor(Guid.NewGuid(), "Actor One", "ACT001", "Description 1", true, Guid.NewGuid());
        var actor2 = new TestActor(Guid.NewGuid(), "Actor Two", "ACT002", "Description 2", true, Guid.NewGuid());
        var actor3 = new TestActor(Guid.NewGuid(), "Different Name", "ACT003", "Description 3", true, Guid.NewGuid());

        using var uow = _unitOfWorkManager.Begin();
        _dbContext.Actors.AddRange(actor1, actor2, actor3);
        await _dbContext.SaveChangesAsync();
        await uow.CompleteAsync();

        // Act
        var actorsWithActorInName = await _dbContext.Actors
            .Where(a => a.Name.Contains("Actor"))
            .ToListAsync();

        // Assert
        actorsWithActorInName.ShouldNotBeNull();
        actorsWithActorInName.Count.ShouldBe(2);
        actorsWithActorInName.ShouldContain(a => a.Name == "Actor One");
        actorsWithActorInName.ShouldContain(a => a.Name == "Actor Two");
        actorsWithActorInName.ShouldNotContain(a => a.Name == "Different Name");
    }

    [Fact]
    public async Task QueryBillers_WithActiveStatus_ShouldReturnActiveBillers()
    {
        // Arrange
        var biller1 = new TestBiller(
            Guid.NewGuid(), Guid.NewGuid(), "Retail", "123456789", "1234567890",
            "Test Bank", "FR1420041010050500013M02606", "BNPAFRPPXXX",
            10000m, 30, DateTime.Now, DateTime.Now.AddYears(1),
            2.5m, "Low", "Verified", "FAT001", null);

        var biller2 = new TestBiller(
            Guid.NewGuid(), Guid.NewGuid(), "Wholesale", "987654321", "0987654321",
            "Another Bank", "FR1420041010050500013M02606", "BNPAFRPPXXX",
            20000m, 45, DateTime.Now, DateTime.Now.AddYears(1),
            3.0m, "Medium", "Verified", "FAT002", null);

        using var uow = _unitOfWorkManager.Begin();
        _dbContext.Billers.AddRange(biller1, biller2);
        await _dbContext.SaveChangesAsync();
        await uow.CompleteAsync();

        // Act
        var activeBillers = await _dbContext.Billers
            .Where(b => b.KycStatus == "Verified")
            .ToListAsync();

        // Assert
        activeBillers.ShouldNotBeNull();
        activeBillers.Count.ShouldBe(2);
        activeBillers.ShouldAllBe(b => b.KycStatus == "Verified");
    }

    #endregion

    #region Relationship Tests

    [Fact]
    public async Task CreateActorWithBiller_ShouldMaintainRelationship()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var actorTypeId = Guid.NewGuid();
        var actor = new TestActor(actorId, "Test Actor", "ACT001", "Description", true, actorTypeId);

        var billerId = Guid.NewGuid();
        var biller = new TestBiller(
            billerId, actorId, "Retail", "123456789", "1234567890",
            "Test Bank", "FR1420041010050500013M02606", "BNPAFRPPXXX",
            10000m, 30, DateTime.Now, DateTime.Now.AddYears(1),
            2.5m, "Low", "Verified", "FAT001", null);

        // Act
        using var uow = _unitOfWorkManager.Begin();
        _dbContext.Actors.Add(actor);
        _dbContext.Billers.Add(biller);
        await _dbContext.SaveChangesAsync();
        await uow.CompleteAsync();

        // Assert
        var savedBiller = await _dbContext.Billers
            .Include(b => b.Actor)
            .FirstOrDefaultAsync(b => b.Id == billerId);

        savedBiller.ShouldNotBeNull();
        savedBiller.Actor.ShouldNotBeNull();
        savedBiller.Actor.Id.ShouldBe(actorId);
        savedBiller.Actor.Name.ShouldBe("Test Actor");
    }

    [Fact]
    public async Task CreateBillerWithBills_ShouldMaintainRelationship()
    {
        // Arrange
        var billerId = Guid.NewGuid();
        var biller = new TestBiller(
            billerId, Guid.NewGuid(), "Retail", "123456789", "1234567890",
            "Test Bank", "FR1420041010050500013M02606", "BNPAFRPPXXX",
            10000m, 30, DateTime.Now, DateTime.Now.AddYears(1),
            2.5m, "Low", "Verified", "FAT001", null);

        var bill1 = new TestBill(
            Guid.NewGuid(), billerId, "BILL001", "EXT001", "Bill 1",
            DateTime.Now, true, "Description 1", "Utilities", "EUR", "High", "Pending", "FT001", "Notes 1");

        var bill2 = new TestBill(
            Guid.NewGuid(), billerId, "BILL002", "EXT002", "Bill 2",
            DateTime.Now, true, "Description 2", "Telecom", "EUR", "Medium", "Pending", "FT002", "Notes 2");

        // Act
        using var uow = _unitOfWorkManager.Begin();
        _dbContext.Billers.Add(biller);
        _dbContext.Bills.AddRange(bill1, bill2);
        await _dbContext.SaveChangesAsync();
        await uow.CompleteAsync();

        // Assert
        var savedBiller = await _dbContext.Billers
            .Include(b => b.Bills)
            .FirstOrDefaultAsync(b => b.Id == billerId);

        savedBiller.ShouldNotBeNull();
        savedBiller.Bills.ShouldNotBeNull();
        savedBiller.Bills.Count.ShouldBe(2);
        savedBiller.Bills.ShouldContain(b => b.Reference == "BILL001");
        savedBiller.Bills.ShouldContain(b => b.Reference == "BILL002");
    }

    #endregion

    #region Transaction Tests

    [Fact]
    public async Task Transaction_Rollback_ShouldNotPersistChanges()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var actorTypeId = Guid.NewGuid();
        var actor = new TestActor(actorId, "Test Actor", "ACT001", "Description", true, actorTypeId);

        // Act
        using var uow = _unitOfWorkManager.Begin();
        _dbContext.Actors.Add(actor);
        await _dbContext.SaveChangesAsync();
        // Note: Not calling uow.CompleteAsync() to simulate rollback

        // Assert
        var savedActor = await _dbContext.Actors.FindAsync(actorId);
        savedActor.ShouldBeNull();
    }

    [Fact]
    public async Task Transaction_Commit_ShouldPersistChanges()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var actorTypeId = Guid.NewGuid();
        var actor = new TestActor(actorId, "Test Actor", "ACT001", "Description", true, actorTypeId);

        // Act
        using var uow = _unitOfWorkManager.Begin();
        _dbContext.Actors.Add(actor);
        await _dbContext.SaveChangesAsync();
        await uow.CompleteAsync();

        // Assert
        var savedActor = await _dbContext.Actors.FindAsync(actorId);
        savedActor.ShouldNotBeNull();
        savedActor.Name.ShouldBe("Test Actor");
    }

    #endregion

    #region Concurrency Tests

    [Fact]
    public async Task Concurrency_UpdateSameEntity_ShouldHandleConcurrency()
    {
        // Arrange
        var actorId = Guid.NewGuid();
        var actorTypeId = Guid.NewGuid();
        var actor = new TestActor(actorId, "Test Actor", "ACT001", "Description", true, actorTypeId);

        using var uow = _unitOfWorkManager.Begin();
        _dbContext.Actors.Add(actor);
        await _dbContext.SaveChangesAsync();
        await uow.CompleteAsync();

        // Act - Simulate concurrent updates
        var actor1 = await _dbContext.Actors.FindAsync(actorId);
        var actor2 = await _dbContext.Actors.FindAsync(actorId);

        actor1!.Name = "Updated Name 1";
        actor2!.Name = "Updated Name 2";

        using var uow1 = _unitOfWorkManager.Begin();
        _dbContext.Actors.Update(actor1);
        await _dbContext.SaveChangesAsync();
        await uow1.CompleteAsync();

        // Assert
        var finalActor = await _dbContext.Actors.FindAsync(actorId);
        finalActor.ShouldNotBeNull();
        finalActor.Name.ShouldBe("Updated Name 1");
    }

    #endregion

    #region Helper Classes

    private class TestActor : Actor
    {
        public TestActor(Guid id, string name, string code, string description, bool isActive, Guid actorTypeId)
            : base(id, name, code, description, isActive, actorTypeId)
        {
        }
    }

    private class TestBiller : Biller
    {
        public TestBiller(
            Guid id, Guid actorId, string businessType, string vatNumber, string bankAccountNumber,
            string bankName, string iban, string swift, decimal creditLimit, int paymentTerms,
            DateTime contractStartDate, DateTime contractEndDate, decimal commissionRate,
            string riskLevel, string kycStatus, string fatouratiId, Guid? parentActorId)
            : base(id, actorId, businessType, vatNumber, bankAccountNumber, bankName, iban, swift,
                  creditLimit, paymentTerms, contractStartDate, contractEndDate, commissionRate,
                  riskLevel, kycStatus, fatouratiId, parentActorId)
        {
        }
    }

    private class TestBill : Bill
    {
        public TestBill(
            Guid id, Guid billerId, string reference, string externalReference, string name,
            DateTime syncDate, bool isActive, string? description = null, string? category = null,
            string? currency = null, string? priority = null, string? status = null,
            string? ftouratiId = null, string? notes = null)
            : base(id, billerId, reference, externalReference, name, syncDate, isActive,
                  description, category, currency, priority, status, ftouratiId, notes)
        {
        }
    }

    #endregion
}
