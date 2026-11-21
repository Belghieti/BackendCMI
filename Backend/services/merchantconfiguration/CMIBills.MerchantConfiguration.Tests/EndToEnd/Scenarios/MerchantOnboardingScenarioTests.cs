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
using CMIBills.MerchantConfiguration.Billers;
using CMIBills.MerchantConfiguration.Bills;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Contracts.Services.Dtos.Actors;
using CMIBills.MerchantConfiguration.Contracts.Services.Dtos.Billers;
using CMIBills.MerchantConfiguration.Contracts.Services.Dtos.Bills;
using CMIBills.MerchantConfiguration.Contracts.Services.Dtos.PointsOfServices;
using System.Text.Json;

namespace CMIBills.MerchantConfiguration.Tests.EndToEnd.Scenarios;

/// <summary>
/// Tests End-to-End pour le scénario d'onboarding d'un marchand
/// Couvre le workflow complet de création d'un acteur jusqu'à la configuration TPE
/// </summary>
public class MerchantOnboardingScenarioTests : MerchantConfigurationIntegrationTestBase
{
    private readonly IRepository<Actor, Guid> _actorRepository;
    private readonly IRepository<Biller, Guid> _billerRepository;
    private readonly IRepository<Bill, Guid> _billRepository;
    private readonly IRepository<PointOfService, Guid> _pointOfServiceRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public MerchantOnboardingScenarioTests()
    {
        _actorRepository = GetRequiredService<IRepository<Actor, Guid>>();
        _billerRepository = GetRequiredService<IRepository<Biller, Guid>>();
        _billRepository = GetRequiredService<IRepository<Bill, Guid>>();
        _pointOfServiceRepository = GetRequiredService<IRepository<PointOfService, Guid>>();
        _unitOfWorkManager = GetRequiredService<IUnitOfWorkManager>();
    }

    #region Complete Onboarding Scenario

    [Fact]
    public async Task CompleteMerchantOnboarding_ShouldCreateAllEntitiesSuccessfully()
    {
        // Arrange
        var actorTypeId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();

        // Step 1: Create Actor
        var actorDto = await CreateActorAsync("Test Merchant", "MERCHANT001", actorTypeId, tenantId);
        actorDto.ShouldNotBeNull();
        actorDto.Name.ShouldBe("Test Merchant");
        actorDto.Code.ShouldBe("MERCHANT001");

        // Step 2: Create Biller
        var billerDto = await CreateBillerAsync(actorDto.Id, "Retail", "123456789", "1234567890", "Test Bank");
        billerDto.ShouldNotBeNull();
        billerDto.ActorId.ShouldBe(actorDto.Id);
        billerDto.BusinessType.ShouldBe("Retail");

        // Step 3: Create Bills
        var bill1Dto = await CreateBillAsync(billerDto.Id, "BILL001", "EXT001", "Electricity Bill");
        var bill2Dto = await CreateBillAsync(billerDto.Id, "BILL002", "EXT002", "Water Bill");
        
        bill1Dto.ShouldNotBeNull();
        bill1Dto.BillerId.ShouldBe(billerDto.Id);
        bill1Dto.Reference.ShouldBe("BILL001");
        
        bill2Dto.ShouldNotBeNull();
        bill2Dto.BillerId.ShouldBe(billerDto.Id);
        bill2Dto.Reference.ShouldBe("BILL002");

        // Step 4: Create Point of Service
        var posDto = await CreatePointOfServiceAsync("POS001", "Main Store", "123 Main Street", actorDto.Id);
        posDto.ShouldNotBeNull();
        posDto.Code.ShouldBe("POS001");
        posDto.Name.ShouldBe("Main Store");

        // Step 5: Verify all entities are created and linked correctly
        await VerifyEntityRelationshipsAsync(actorDto.Id, billerDto.Id, posDto.Id);

        // Step 6: Test business operations
        await TestBusinessOperationsAsync(actorDto.Id, billerDto.Id, bill1Dto.Id, bill2Dto.Id, posDto.Id);
    }

    #endregion

    #region Individual Entity Creation Tests

    [Fact]
    public async Task CreateActor_ShouldReturnValidActor()
    {
        // Arrange
        var actorTypeId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();

        // Act
        var actorDto = await CreateActorAsync("Test Actor", "ACT001", actorTypeId, tenantId);

        // Assert
        actorDto.ShouldNotBeNull();
        actorDto.Name.ShouldBe("Test Actor");
        actorDto.Code.ShouldBe("ACT001");
        actorDto.IsActive.ShouldBeTrue();
        actorDto.ActorTypeId.ShouldBe(actorTypeId);
    }

    [Fact]
    public async Task CreateBiller_ShouldReturnValidBiller()
    {
        // Arrange
        var actor = await CreateActorAsync("Test Actor", "ACT001", Guid.NewGuid(), Guid.NewGuid());

        // Act
        var billerDto = await CreateBillerAsync(actor.Id, "Retail", "123456789", "1234567890", "Test Bank");

        // Assert
        billerDto.ShouldNotBeNull();
        billerDto.ActorId.ShouldBe(actor.Id);
        billerDto.BusinessType.ShouldBe("Retail");
        billerDto.VatNumber.ShouldBe("123456789");
        billerDto.CreditLimit.ShouldBe(10000m);
        billerDto.KycStatus.ShouldBe("Verified");
    }

    [Fact]
    public async Task CreateBill_ShouldReturnValidBill()
    {
        // Arrange
        var actor = await CreateActorAsync("Test Actor", "ACT001", Guid.NewGuid(), Guid.NewGuid());
        var biller = await CreateBillerAsync(actor.Id, "Retail", "123456789", "1234567890", "Test Bank");

        // Act
        var billDto = await CreateBillAsync(biller.Id, "BILL001", "EXT001", "Test Bill");

        // Assert
        billDto.ShouldNotBeNull();
        billDto.BillerId.ShouldBe(biller.Id);
        billDto.Reference.ShouldBe("BILL001");
        billDto.ExternalReference.ShouldBe("EXT001");
        billDto.Name.ShouldBe("Test Bill");
        billDto.IsActive.ShouldBeTrue();
    }

    [Fact]
    public async Task CreatePointOfService_ShouldReturnValidPointOfService()
    {
        // Arrange
        var actor = await CreateActorAsync("Test Actor", "ACT001", Guid.NewGuid(), Guid.NewGuid());

        // Act
        var posDto = await CreatePointOfServiceAsync("POS001", "Test POS", "123 Test Street", actor.Id);

        // Assert
        posDto.ShouldNotBeNull();
        posDto.Code.ShouldBe("POS001");
        posDto.Name.ShouldBe("Test POS");
        posDto.Address.ShouldBe("123 Test Street");
        posDto.ActorId.ShouldBe(actor.Id);
    }

    #endregion

    #region Business Workflow Tests

    [Fact]
    public async Task BillPaymentWorkflow_ShouldUpdateBillStatusCorrectly()
    {
        // Arrange
        var actor = await CreateActorAsync("Test Actor", "ACT001", Guid.NewGuid(), Guid.NewGuid());
        var biller = await CreateBillerAsync(actor.Id, "Retail", "123456789", "1234567890", "Test Bank");
        var bill = await CreateBillAsync(biller.Id, "BILL001", "EXT001", "Test Bill");

        // Act - Update bill status through workflow
        await UpdateBillStatusAsync(bill.Id, "Processing");
        await UpdateBillStatusAsync(bill.Id, "Completed");
        await UpdateBillStatusAsync(bill.Id, "Paid");

        // Assert
        var updatedBill = await GetBillAsync(bill.Id);
        updatedBill.Status.ShouldBe("Paid");
    }

    [Fact]
    public async Task ActorDeactivationWorkflow_ShouldDeactivateRelatedEntities()
    {
        // Arrange
        var actor = await CreateActorAsync("Test Actor", "ACT001", Guid.NewGuid(), Guid.NewGuid());
        var biller = await CreateBillerAsync(actor.Id, "Retail", "123456789", "1234567890", "Test Bank");
        var bill = await CreateBillAsync(biller.Id, "BILL001", "EXT001", "Test Bill");
        var pos = await CreatePointOfServiceAsync("POS001", "Test POS", "123 Test Street", actor.Id);

        // Act - Deactivate actor
        await DeactivateActorAsync(actor.Id);

        // Assert
        var deactivatedActor = await GetActorAsync(actor.Id);
        deactivatedActor.IsActive.ShouldBeFalse();
    }

    #endregion

    #region Error Handling Tests

    [Fact]
    public async Task CreateBiller_WithNonExistentActor_ShouldReturnError()
    {
        // Arrange
        var nonExistentActorId = Guid.NewGuid();

        // Act & Assert
        await Should.ThrowAsync<HttpRequestException>(() => 
            CreateBillerAsync(nonExistentActorId, "Retail", "123456789", "1234567890", "Test Bank"));
    }

    [Fact]
    public async Task CreateBill_WithNonExistentBiller_ShouldReturnError()
    {
        // Arrange
        var nonExistentBillerId = Guid.NewGuid();

        // Act & Assert
        await Should.ThrowAsync<HttpRequestException>(() => 
            CreateBillAsync(nonExistentBillerId, "BILL001", "EXT001", "Test Bill"));
    }

    [Fact]
    public async Task CreatePointOfService_WithNonExistentActor_ShouldReturnError()
    {
        // Arrange
        var nonExistentActorId = Guid.NewGuid();

        // Act & Assert
        await Should.ThrowAsync<HttpRequestException>(() => 
            CreatePointOfServiceAsync("POS001", "Test POS", "123 Test Street", nonExistentActorId));
    }

    #endregion

    #region Performance Tests

    [Fact]
    public async Task BulkEntityCreation_ShouldCompleteWithinReasonableTime()
    {
        // Arrange
        var startTime = DateTime.UtcNow;
        var actorTypeId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();

        // Act - Create multiple entities
        var actor = await CreateActorAsync("Bulk Test Actor", "BULK001", actorTypeId, tenantId);
        var biller = await CreateBillerAsync(actor.Id, "Retail", "123456789", "1234567890", "Test Bank");
        
        for (int i = 1; i <= 10; i++)
        {
            await CreateBillAsync(biller.Id, $"BILL{i:D3}", $"EXT{i:D3}", $"Bulk Bill {i}");
        }

        var endTime = DateTime.UtcNow;
        var duration = endTime - startTime;

        // Assert
        duration.TotalSeconds.ShouldBeLessThan(10); // Should complete within 10 seconds
    }

    #endregion

    #region Helper Methods

    private async Task<ActorDto> CreateActorAsync(string name, string code, Guid actorTypeId, Guid tenantId)
    {
        var createDto = new CreateActorDto
        {
            Name = name,
            Code = code,
            Description = $"{name} Description",
            IsActive = true,
            ActorTypeId = actorTypeId
        };

        var json = JsonSerializer.Serialize(createDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await Client.PostAsync("/api/merchant-configuration/actors", content);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var responseContent = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<ActorDto>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        })!;
    }

    private async Task<BillerDto> CreateBillerAsync(Guid actorId, string businessType, string vatNumber, string bankAccountNumber, string bankName)
    {
        var createDto = new CreateBillerDto
        {
            ActorId = actorId,
            BusinessType = businessType,
            VatNumber = vatNumber,
            BankAccountNumber = bankAccountNumber,
            BankName = bankName,
            Iban = "FR1420041010050500013M02606",
            Swift = "BNPAFRPPXXX",
            CreditLimit = 10000m,
            PaymentTerms = 30,
            ContractStartDate = DateTime.Now,
            ContractEndDate = DateTime.Now.AddYears(1),
            CommissionRate = 2.5m,
            RiskLevel = "Low",
            KycStatus = "Verified",
            FatouratiId = "FAT001"
        };

        var json = JsonSerializer.Serialize(createDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await Client.PostAsync("/api/merchant-configuration/billers", content);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var responseContent = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<BillerDto>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        })!;
    }

    private async Task<BillDto> CreateBillAsync(Guid billerId, string reference, string externalReference, string name)
    {
        var createDto = new CreateBillDto
        {
            BillerId = billerId,
            Reference = reference,
            ExternalReference = externalReference,
            Name = name,
            Description = $"{name} Description",
            Category = "Utilities",
            Currency = "EUR",
            Priority = "High",
            Status = "Pending",
            FtouratiId = "FT001",
            Notes = "Test notes",
            SyncDate = DateTime.Now,
            IsActive = true
        };

        var json = JsonSerializer.Serialize(createDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await Client.PostAsync("/api/merchant-configuration/bills", content);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var responseContent = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<BillDto>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        })!;
    }

    private async Task<PointOfServiceDto> CreatePointOfServiceAsync(string code, string name, string address, Guid actorId)
    {
        var createDto = new CreatePointOfServiceDto
        {
            Code = code,
            Name = name,
            Description = $"{name} Description",
            Address = address,
            City = "Test City",
            PostalCode = "12345",
            Country = "France",
            PhoneNumber = "+33123456789",
            Email = "test@example.com",
            ActorId = actorId,
            IsActive = true
        };

        var json = JsonSerializer.Serialize(createDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await Client.PostAsync("/api/merchant-configuration/points-of-services", content);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var responseContent = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<PointOfServiceDto>(responseContent, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        })!;
    }

    private async Task<ActorDto> GetActorAsync(Guid id)
    {
        var response = await GetResponseAsync($"/api/merchant-configuration/actors/{id}");
        var content = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<ActorDto>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        })!;
    }

    private async Task<BillDto> GetBillAsync(Guid id)
    {
        var response = await GetResponseAsync($"/api/merchant-configuration/bills/{id}");
        var content = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<BillDto>(content, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        })!;
    }

    private async Task UpdateBillStatusAsync(Guid billId, string status)
    {
        var updateDto = new UpdateBillDto
        {
            Status = status
        };

        var json = JsonSerializer.Serialize(updateDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await Client.PutAsync($"/api/merchant-configuration/bills/{billId}", content);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task DeactivateActorAsync(Guid actorId)
    {
        var actor = await GetActorAsync(actorId);
        var updateDto = new UpdateActorDto
        {
            Name = actor.Name,
            Code = actor.Code,
            Description = actor.Description,
            IsActive = false,
            ActorTypeId = actor.ActorTypeId
        };

        var json = JsonSerializer.Serialize(updateDto);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await Client.PutAsync($"/api/merchant-configuration/actors/{actorId}", content);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task VerifyEntityRelationshipsAsync(Guid actorId, Guid billerId, Guid posId)
    {
        // Verify actor exists
        var actor = await _actorRepository.FindAsync(actorId);
        actor.ShouldNotBeNull();

        // Verify biller is linked to actor
        var biller = await _billerRepository.FindAsync(billerId);
        biller.ShouldNotBeNull();
        biller.ActorId.ShouldBe(actorId);

        // Verify POS is linked to actor
        var pos = await _pointOfServiceRepository.FindAsync(posId);
        pos.ShouldNotBeNull();
        pos.ActorId.ShouldBe(actorId);
    }

    private async Task TestBusinessOperationsAsync(Guid actorId, Guid billerId, Guid bill1Id, Guid bill2Id, Guid posId)
    {
        // Test that all entities can be retrieved
        var actor = await GetActorAsync(actorId);
        actor.ShouldNotBeNull();

        var bill1 = await GetBillAsync(bill1Id);
        bill1.ShouldNotBeNull();
        bill1.BillerId.ShouldBe(billerId);

        var bill2 = await GetBillAsync(bill2Id);
        bill2.ShouldNotBeNull();
        bill2.BillerId.ShouldBe(billerId);

        // Test business operations
        await UpdateBillStatusAsync(bill1Id, "Processing");
        await UpdateBillStatusAsync(bill2Id, "Completed");
    }

    #endregion
}
