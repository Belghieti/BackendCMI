using System;
using Shouldly;
using Xunit;
using CMIBills.MerchantConfiguration.Bills;
using Volo.Abp;

namespace CMIBills.MerchantConfiguration.Tests.Unit.Domain.Entities;

/// <summary>
/// Tests unitaires pour l'entité Bill
/// Couvre la logique métier, validation et comportements de l'entité
/// </summary>
public class BillTests
{
    private readonly Guid _testBillerId = Guid.NewGuid();
    private readonly Guid _testTenantId = Guid.NewGuid();

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateBill()
    {
        // Arrange
        var id = Guid.NewGuid();
        var reference = "BILL001";
        var externalReference = "EXT001";
        var name = "Test Bill";
        var syncDate = DateTime.Now;
        var isActive = true;
        var description = "Test Bill Description";
        var category = "Utilities";
        var currency = "EUR";
        var priority = "High";
        var status = "Pending";
        var ftouratiId = "FT001";
        var notes = "Test notes";

        // Act
        var bill = new TestBill(
            id, _testBillerId, reference, externalReference, name, syncDate, isActive,
            description, category, currency, priority, status, ftouratiId, notes);

        // Assert
        bill.Id.ShouldBe(id);
        bill.BillerId.ShouldBe(_testBillerId);
        bill.Reference.ShouldBe(reference);
        bill.ExternalReference.ShouldBe(externalReference);
        bill.Name.ShouldBe(name);
        bill.SyncDate.ShouldBe(syncDate);
        bill.IsActive.ShouldBe(isActive);
        bill.Description.ShouldBe(description);
        bill.Category.ShouldBe(category);
        bill.Currency.ShouldBe(currency);
        bill.Priority.ShouldBe(priority);
        bill.Status.ShouldBe(status);
        bill.FtouratiId.ShouldBe(ftouratiId);
        bill.Notes.ShouldBe(notes);
    }

    [Fact]
    public void Constructor_WithMinimalParameters_ShouldCreateBill()
    {
        // Arrange
        var id = Guid.NewGuid();
        var reference = "BILL001";
        var externalReference = "EXT001";
        var name = "Test Bill";
        var syncDate = DateTime.Now;
        var isActive = true;

        // Act
        var bill = new TestBill(
            id, _testBillerId, reference, externalReference, name, syncDate, isActive);

        // Assert
        bill.Id.ShouldBe(id);
        bill.BillerId.ShouldBe(_testBillerId);
        bill.Reference.ShouldBe(reference);
        bill.ExternalReference.ShouldBe(externalReference);
        bill.Name.ShouldBe(name);
        bill.SyncDate.ShouldBe(syncDate);
        bill.IsActive.ShouldBe(isActive);
        bill.Description.ShouldBeNull();
        bill.Category.ShouldBeNull();
        bill.Currency.ShouldBeNull();
        bill.Priority.ShouldBeNull();
        bill.Status.ShouldBeNull();
        bill.FtouratiId.ShouldBeNull();
        bill.Notes.ShouldBeNull();
    }

    [Fact]
    public void Constructor_WithNullReference_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        string reference = null!;
        var externalReference = "EXT001";
        var name = "Test Bill";
        var syncDate = DateTime.Now;
        var isActive = true;

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => new TestBill(
            id, _testBillerId, reference, externalReference, name, syncDate, isActive));
    }

    [Fact]
    public void Constructor_WithNullExternalReference_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var reference = "BILL001";
        string externalReference = null!;
        var name = "Test Bill";
        var syncDate = DateTime.Now;
        var isActive = true;

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => new TestBill(
            id, _testBillerId, reference, externalReference, name, syncDate, isActive));
    }

    [Fact]
    public void Constructor_WithNullName_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var reference = "BILL001";
        var externalReference = "EXT001";
        string name = null!;
        var syncDate = DateTime.Now;
        var isActive = true;

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => new TestBill(
            id, _testBillerId, reference, externalReference, name, syncDate, isActive));
    }

    [Fact]
    public void Constructor_WithEmptyReference_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var reference = "";
        var externalReference = "EXT001";
        var name = "Test Bill";
        var syncDate = DateTime.Now;
        var isActive = true;

        // Act & Assert
        Should.Throw<ArgumentException>(() => new TestBill(
            id, _testBillerId, reference, externalReference, name, syncDate, isActive));
    }

    [Fact]
    public void Constructor_WithEmptyExternalReference_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var reference = "BILL001";
        var externalReference = "";
        var name = "Test Bill";
        var syncDate = DateTime.Now;
        var isActive = true;

        // Act & Assert
        Should.Throw<ArgumentException>(() => new TestBill(
            id, _testBillerId, reference, externalReference, name, syncDate, isActive));
    }

    [Fact]
    public void Constructor_WithEmptyName_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var reference = "BILL001";
        var externalReference = "EXT001";
        var name = "";
        var syncDate = DateTime.Now;
        var isActive = true;

        // Act & Assert
        Should.Throw<ArgumentException>(() => new TestBill(
            id, _testBillerId, reference, externalReference, name, syncDate, isActive));
    }

    #endregion

    #region Business Logic Tests

    [Fact]
    public void Activate_ShouldSetIsActiveToTrue()
    {
        // Arrange
        var bill = CreateTestBill();
        bill.IsActive = false;

        // Act
        bill.IsActive = true;

        // Assert
        bill.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void Deactivate_ShouldSetIsActiveToFalse()
    {
        // Arrange
        var bill = CreateTestBill();
        bill.IsActive = true;

        // Act
        bill.IsActive = false;

        // Assert
        bill.IsActive.ShouldBeFalse();
    }

    [Fact]
    public void UpdateStatus_WithValidStatus_ShouldUpdateStatus()
    {
        // Arrange
        var bill = CreateTestBill();
        var newStatus = "Paid";

        // Act
        bill.Status = newStatus;

        // Assert
        bill.Status.ShouldBe(newStatus);
    }

    [Fact]
    public void UpdatePriority_WithValidPriority_ShouldUpdatePriority()
    {
        // Arrange
        var bill = CreateTestBill();
        var newPriority = "Low";

        // Act
        bill.Priority = newPriority;

        // Assert
        bill.Priority.ShouldBe(newPriority);
    }

    [Fact]
    public void UpdateCategory_WithValidCategory_ShouldUpdateCategory()
    {
        // Arrange
        var bill = CreateTestBill();
        var newCategory = "Telecommunications";

        // Act
        bill.Category = newCategory;

        // Assert
        bill.Category.ShouldBe(newCategory);
    }

    [Fact]
    public void UpdateCurrency_WithValidCurrency_ShouldUpdateCurrency()
    {
        // Arrange
        var bill = CreateTestBill();
        var newCurrency = "USD";

        // Act
        bill.Currency = newCurrency;

        // Assert
        bill.Currency.ShouldBe(newCurrency);
    }

    [Fact]
    public void UpdateDescription_WithValidDescription_ShouldUpdateDescription()
    {
        // Arrange
        var bill = CreateTestBill();
        var newDescription = "Updated bill description";

        // Act
        bill.Description = newDescription;

        // Assert
        bill.Description.ShouldBe(newDescription);
    }

    [Fact]
    public void UpdateNotes_WithValidNotes_ShouldUpdateNotes()
    {
        // Arrange
        var bill = CreateTestBill();
        var newNotes = "Updated notes";

        // Act
        bill.Notes = newNotes;

        // Assert
        bill.Notes.ShouldBe(newNotes);
    }

    [Fact]
    public void UpdateSyncDate_WithValidDate_ShouldUpdateSyncDate()
    {
        // Arrange
        var bill = CreateTestBill();
        var newSyncDate = DateTime.Now.AddDays(1);

        // Act
        bill.SyncDate = newSyncDate;

        // Assert
        bill.SyncDate.ShouldBe(newSyncDate);
    }

    [Fact]
    public void UpdateFtouratiId_WithValidId_ShouldUpdateFtouratiId()
    {
        // Arrange
        var bill = CreateTestBill();
        var newFtouratiId = "FT002";

        // Act
        bill.FtouratiId = newFtouratiId;

        // Assert
        bill.FtouratiId.ShouldBe(newFtouratiId);
    }

    #endregion

    #region Status Transition Tests

    [Theory]
    [InlineData("Pending", "Processing")]
    [InlineData("Processing", "Completed")]
    [InlineData("Completed", "Paid")]
    [InlineData("Pending", "Cancelled")]
    [InlineData("Processing", "Failed")]
    public void StatusTransition_WithValidTransitions_ShouldUpdateStatus(string fromStatus, string toStatus)
    {
        // Arrange
        var bill = CreateTestBill();
        bill.Status = fromStatus;

        // Act
        bill.Status = toStatus;

        // Assert
        bill.Status.ShouldBe(toStatus);
    }

    #endregion

    #region Multi-Tenancy Tests

    [Fact]
    public void SetTenantId_ShouldSetTenantId()
    {
        // Arrange
        var bill = CreateTestBill();

        // Act
        bill.TenantId = _testTenantId;

        // Assert
        bill.TenantId.ShouldBe(_testTenantId);
    }

    [Fact]
    public void ClearTenantId_ShouldSetTenantIdToNull()
    {
        // Arrange
        var bill = CreateTestBill();
        bill.TenantId = _testTenantId;

        // Act
        bill.TenantId = null;

        // Assert
        bill.TenantId.ShouldBeNull();
    }

    #endregion

    #region Audit Tests

    [Fact]
    public void Bill_ShouldInheritAuditProperties()
    {
        // Arrange & Act
        var bill = CreateTestBill();

        // Assert
        bill.ShouldBeAssignableTo<FullAuditedAggregateRoot<Guid>>();
        bill.CreationTime.ShouldNotBe(default);
        bill.CreatorId.ShouldNotBeNull();
    }

    #endregion

    #region Helper Methods

    private TestBill CreateTestBill()
    {
        return new TestBill(
            Guid.NewGuid(),
            _testBillerId,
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
    }

    #endregion

    #region Test Helper Class

    /// <summary>
    /// Classe de test pour accéder aux membres protégés de BillBase
    /// </summary>
    private class TestBill : BillBase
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
