using System;
using Shouldly;
using Xunit;
using CMIBills.MerchantConfiguration.Billers;
using Volo.Abp;

namespace CMIBills.MerchantConfiguration.Tests.Unit.Domain.Entities;

/// <summary>
/// Tests unitaires pour l'entité Biller
/// Couvre la logique métier, validation et comportements de l'entité
/// </summary>
public class BillerTests
{
    private readonly Guid _testActorId = Guid.NewGuid();
    private readonly Guid _testTenantId = Guid.NewGuid();

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldCreateBiller()
    {
        // Arrange
        var id = Guid.NewGuid();
        var businessType = "Retail";
        var vatNumber = "123456789";
        var bankAccountNumber = "1234567890";
        var bankName = "Test Bank";
        var iban = "FR1420041010050500013M02606";
        var swift = "BNPAFRPPXXX";
        var creditLimit = 10000m;
        var paymentTerms = 30;
        var contractStartDate = DateTime.Now;
        var contractEndDate = DateTime.Now.AddYears(1);
        var commissionRate = 2.5m;
        var riskLevel = "Low";
        var kycStatus = "Verified";
        var fatouratiId = "FAT001";

        // Act
        var biller = new TestBiller(
            id, _testActorId, businessType, vatNumber, bankAccountNumber, bankName,
            iban, swift, creditLimit, paymentTerms, contractStartDate, contractEndDate,
            commissionRate, riskLevel, kycStatus, fatouratiId, null);

        // Assert
        biller.Id.ShouldBe(id);
        biller.ActorId.ShouldBe(_testActorId);
        biller.BusinessType.ShouldBe(businessType);
        biller.VatNumber.ShouldBe(vatNumber);
        biller.BankAccountNumber.ShouldBe(bankAccountNumber);
        biller.BankName.ShouldBe(bankName);
        biller.Iban.ShouldBe(iban);
        biller.Swift.ShouldBe(swift);
        biller.CreditLimit.ShouldBe(creditLimit);
        biller.PaymentTerms.ShouldBe(paymentTerms);
        biller.ContractStartDate.ShouldBe(contractStartDate);
        biller.ContractEndDate.ShouldBe(contractEndDate);
        biller.CommissionRate.ShouldBe(commissionRate);
        biller.RiskLevel.ShouldBe(riskLevel);
        biller.KycStatus.ShouldBe(kycStatus);
        biller.FatouratiId.ShouldBe(fatouratiId);
    }

    [Fact]
    public void Constructor_WithNullBusinessType_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        string businessType = null!;
        var vatNumber = "123456789";
        var bankAccountNumber = "1234567890";
        var bankName = "Test Bank";
        var iban = "FR1420041010050500013M02606";
        var swift = "BNPAFRPPXXX";
        var creditLimit = 10000m;
        var paymentTerms = 30;
        var contractStartDate = DateTime.Now;
        var contractEndDate = DateTime.Now.AddYears(1);
        var commissionRate = 2.5m;
        var riskLevel = "Low";
        var kycStatus = "Verified";
        var fatouratiId = "FAT001";

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => new TestBiller(
            id, _testActorId, businessType, vatNumber, bankAccountNumber, bankName,
            iban, swift, creditLimit, paymentTerms, contractStartDate, contractEndDate,
            commissionRate, riskLevel, kycStatus, fatouratiId, null));
    }

    [Fact]
    public void Constructor_WithNullVatNumber_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var businessType = "Retail";
        string vatNumber = null!;
        var bankAccountNumber = "1234567890";
        var bankName = "Test Bank";
        var iban = "FR1420041010050500013M02606";
        var swift = "BNPAFRPPXXX";
        var creditLimit = 10000m;
        var paymentTerms = 30;
        var contractStartDate = DateTime.Now;
        var contractEndDate = DateTime.Now.AddYears(1);
        var commissionRate = 2.5m;
        var riskLevel = "Low";
        var kycStatus = "Verified";
        var fatouratiId = "FAT001";

        // Act & Assert
        Should.Throw<ArgumentNullException>(() => new TestBiller(
            id, _testActorId, businessType, vatNumber, bankAccountNumber, bankName,
            iban, swift, creditLimit, paymentTerms, contractStartDate, contractEndDate,
            commissionRate, riskLevel, kycStatus, fatouratiId, null));
    }

    [Fact]
    public void Constructor_WithNegativeCreditLimit_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var businessType = "Retail";
        var vatNumber = "123456789";
        var bankAccountNumber = "1234567890";
        var bankName = "Test Bank";
        var iban = "FR1420041010050500013M02606";
        var swift = "BNPAFRPPXXX";
        var creditLimit = -1000m; // Negative credit limit
        var paymentTerms = 30;
        var contractStartDate = DateTime.Now;
        var contractEndDate = DateTime.Now.AddYears(1);
        var commissionRate = 2.5m;
        var riskLevel = "Low";
        var kycStatus = "Verified";
        var fatouratiId = "FAT001";

        // Act & Assert
        Should.Throw<ArgumentException>(() => new TestBiller(
            id, _testActorId, businessType, vatNumber, bankAccountNumber, bankName,
            iban, swift, creditLimit, paymentTerms, contractStartDate, contractEndDate,
            commissionRate, riskLevel, kycStatus, fatouratiId, null));
    }

    [Fact]
    public void Constructor_WithNegativePaymentTerms_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var businessType = "Retail";
        var vatNumber = "123456789";
        var bankAccountNumber = "1234567890";
        var bankName = "Test Bank";
        var iban = "FR1420041010050500013M02606";
        var swift = "BNPAFRPPXXX";
        var creditLimit = 10000m;
        var paymentTerms = -10; // Negative payment terms
        var contractStartDate = DateTime.Now;
        var contractEndDate = DateTime.Now.AddYears(1);
        var commissionRate = 2.5m;
        var riskLevel = "Low";
        var kycStatus = "Verified";
        var fatouratiId = "FAT001";

        // Act & Assert
        Should.Throw<ArgumentException>(() => new TestBiller(
            id, _testActorId, businessType, vatNumber, bankAccountNumber, bankName,
            iban, swift, creditLimit, paymentTerms, contractStartDate, contractEndDate,
            commissionRate, riskLevel, kycStatus, fatouratiId, null));
    }

    [Fact]
    public void Constructor_WithNegativeCommissionRate_ShouldThrowException()
    {
        // Arrange
        var id = Guid.NewGuid();
        var businessType = "Retail";
        var vatNumber = "123456789";
        var bankAccountNumber = "1234567890";
        var bankName = "Test Bank";
        var iban = "FR1420041010050500013M02606";
        var swift = "BNPAFRPPXXX";
        var creditLimit = 10000m;
        var paymentTerms = 30;
        var contractStartDate = DateTime.Now;
        var contractEndDate = DateTime.Now.AddYears(1);
        var commissionRate = -1.0m; // Negative commission rate
        var riskLevel = "Low";
        var kycStatus = "Verified";
        var fatouratiId = "FAT001";

        // Act & Assert
        Should.Throw<ArgumentException>(() => new TestBiller(
            id, _testActorId, businessType, vatNumber, bankAccountNumber, bankName,
            iban, swift, creditLimit, paymentTerms, contractStartDate, contractEndDate,
            commissionRate, riskLevel, kycStatus, fatouratiId, null));
    }

    #endregion

    #region Business Logic Tests

    [Fact]
    public void UpdateCreditLimit_WithValidAmount_ShouldUpdateCreditLimit()
    {
        // Arrange
        var biller = CreateTestBiller();
        var newCreditLimit = 15000m;

        // Act
        biller.CreditLimit = newCreditLimit;

        // Assert
        biller.CreditLimit.ShouldBe(newCreditLimit);
    }

    [Fact]
    public void UpdateCommissionRate_WithValidRate_ShouldUpdateCommissionRate()
    {
        // Arrange
        var biller = CreateTestBiller();
        var newCommissionRate = 3.0m;

        // Act
        biller.CommissionRate = newCommissionRate;

        // Assert
        biller.CommissionRate.ShouldBe(newCommissionRate);
    }

    [Fact]
    public void UpdateKycStatus_WithValidStatus_ShouldUpdateKycStatus()
    {
        // Arrange
        var biller = CreateTestBiller();
        var newKycStatus = "Pending";

        // Act
        biller.KycStatus = newKycStatus;

        // Assert
        biller.KycStatus.ShouldBe(newKycStatus);
    }

    [Fact]
    public void UpdateRiskLevel_WithValidLevel_ShouldUpdateRiskLevel()
    {
        // Arrange
        var biller = CreateTestBiller();
        var newRiskLevel = "Medium";

        // Act
        biller.RiskLevel = newRiskLevel;

        // Assert
        biller.RiskLevel.ShouldBe(newRiskLevel);
    }

    [Fact]
    public void SetParentActor_WithValidParentId_ShouldSetParentActorId()
    {
        // Arrange
        var biller = CreateTestBiller();
        var parentActorId = Guid.NewGuid();

        // Act
        biller.ParentActorId = parentActorId;

        // Assert
        biller.ParentActorId.ShouldBe(parentActorId);
    }

    [Fact]
    public void ClearParentActor_ShouldSetParentActorIdToNull()
    {
        // Arrange
        var biller = CreateTestBiller();
        biller.ParentActorId = Guid.NewGuid();

        // Act
        biller.ParentActorId = null;

        // Assert
        biller.ParentActorId.ShouldBeNull();
    }

    #endregion

    #region Contract Validation Tests

    [Fact]
    public void ContractEndDate_BeforeStartDate_ShouldBeValid()
    {
        // Arrange
        var id = Guid.NewGuid();
        var businessType = "Retail";
        var vatNumber = "123456789";
        var bankAccountNumber = "1234567890";
        var bankName = "Test Bank";
        var iban = "FR1420041010050500013M02606";
        var swift = "BNPAFRPPXXX";
        var creditLimit = 10000m;
        var paymentTerms = 30;
        var contractStartDate = DateTime.Now.AddYears(1);
        var contractEndDate = DateTime.Now; // End before start
        var commissionRate = 2.5m;
        var riskLevel = "Low";
        var kycStatus = "Verified";
        var fatouratiId = "FAT001";

        // Act & Assert
        // Note: This test assumes the business logic allows this scenario
        // If not, the constructor should throw an exception
        var biller = new TestBiller(
            id, _testActorId, businessType, vatNumber, bankAccountNumber, bankName,
            iban, swift, creditLimit, paymentTerms, contractStartDate, contractEndDate,
            commissionRate, riskLevel, kycStatus, fatouratiId, null);

        biller.ContractStartDate.ShouldBe(contractStartDate);
        biller.ContractEndDate.ShouldBe(contractEndDate);
    }

    #endregion

    #region Multi-Tenancy Tests

    [Fact]
    public void SetTenantId_ShouldSetTenantId()
    {
        // Arrange
        var biller = CreateTestBiller();

        // Act
        biller.TenantId = _testTenantId;

        // Assert
        biller.TenantId.ShouldBe(_testTenantId);
    }

    [Fact]
    public void ClearTenantId_ShouldSetTenantIdToNull()
    {
        // Arrange
        var biller = CreateTestBiller();
        biller.TenantId = _testTenantId;

        // Act
        biller.TenantId = null;

        // Assert
        biller.TenantId.ShouldBeNull();
    }

    #endregion

    #region Audit Tests

    [Fact]
    public void Biller_ShouldInheritAuditProperties()
    {
        // Arrange & Act
        var biller = CreateTestBiller();

        // Assert
        biller.ShouldBeAssignableTo<FullAuditedAggregateRoot<Guid>>();
        biller.CreationTime.ShouldNotBe(default);
        biller.CreatorId.ShouldNotBeNull();
    }

    #endregion

    #region Helper Methods

    private TestBiller CreateTestBiller()
    {
        return new TestBiller(
            Guid.NewGuid(),
            _testActorId,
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
    }

    #endregion

    #region Test Helper Class

    /// <summary>
    /// Classe de test pour accéder aux membres protégés de BillerBase
    /// </summary>
    private class TestBiller : BillerBase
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

    #endregion
}
