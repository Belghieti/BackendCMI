using CMIBills.MerchantConfiguration.ActorRelationTypes;
using CMIBills.MerchantConfiguration.ActorTypes;
using CMIBills.MerchantConfiguration.Consts;
using CMIBills.MerchantConfiguration.FatouratiSystemKeys;
using CMIBills.MerchantConfiguration.TerminalTypes;
using CMIBills.Shared.Fatourati;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace CMIBills.MerchantConfiguration.Data;

public class MerchantConfigurationDataSeeder : ITransientDependency
{
    private readonly ILogger<MerchantConfigurationDataSeeder> _logger;
    private readonly IActorTypeRepository _actorTypeRepo;
    private readonly IActorRelationTypeRepository _actorRelationTypeRepo;
    private readonly ITerminalTypeRepository _terminalTypeRepo;
    private readonly IFatouratiSystemKeyRepository _fatouratiSystemKeyRepo;
    private readonly IFatouratiKeyProtector _fatouratiKeyProtector;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IUnitOfWorkManager _unitOfWorkManager;


    public MerchantConfigurationDataSeeder(
        IActorTypeRepository actorTypeRepo,
        IActorRelationTypeRepository actorRelationTypeRepo,
        ITerminalTypeRepository terminalTypeRepo,
        IFatouratiSystemKeyRepository fatouratiSystemKeyRepo,
        IFatouratiKeyProtector fatouratiKeyProtector,
        IGuidGenerator guidGenerator,
        IUnitOfWorkManager unitOfWorkManager,
        ILogger<MerchantConfigurationDataSeeder> logger)
    {
        _actorTypeRepo = actorTypeRepo;
        _actorRelationTypeRepo = actorRelationTypeRepo;
        _terminalTypeRepo = terminalTypeRepo;
        _fatouratiSystemKeyRepo = fatouratiSystemKeyRepo;
        _fatouratiKeyProtector = fatouratiKeyProtector;
        _guidGenerator = guidGenerator;
        _unitOfWorkManager = unitOfWorkManager;
        _logger = logger;
    }

    public async Task SeedAsync(Guid? tenantId = null)
    {
        _logger.LogInformation("Seeding data...");

        using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

        await SeedActorTypesAsync();
        await SeedActorRelationTypesAsync();
        await SeedTerminalTypesAsync();
        await SeedFatouratiSystemKeysAsync();

        await uow.CompleteAsync();
    }

    private async Task SeedActorTypesAsync()
    {
        var actorTypes = new[]
        {
            new { Code = ActorTypeCodes.OPERATOR, Label = "Operator", Description = "Operator actor type" },
            new { Code = ActorTypeCodes.PDV, Label = "Point of Sale", Description = "Point of Sale actor type" },
            new { Code = ActorTypeCodes.TERMINAL, Label = "Terminal", Description = "Terminal actor type" },
            new { Code = ActorTypeCodes.BILLER, Label = "Biller", Description = "Biller actor type" }
        };

        var existingCodes = (await _actorTypeRepo.GetListAsync())
            .Select(x => x.Code)
            .ToHashSet();

        foreach (var at in actorTypes)
        {
            if (!existingCodes.Contains(at.Code))
            {
                await _actorTypeRepo.InsertAsync(
                    new ActorType(
                        _guidGenerator.Create(),
                        at.Code,
                        at.Label,
                        at.Description,
                        true
                    ),
                    autoSave: true
                );

                _logger.LogInformation("Seeded ActorType: {Code}", at.Code);
            }
        }
    }

    private async Task SeedActorRelationTypesAsync()
    {
        var relationTypes = new[]
        {
            new { Code = ActorRelationTypeCodes.OPERATOR_BILLER, Label = "Operator to Biller", Description = "Relation between Operator and Biller", IsBidirectional = false },
            new { Code = ActorRelationTypeCodes.TERMINAL_PDV, Label = "Terminal to PDV", Description = "Relation between Terminal and PDV", IsBidirectional = false }
        };

        var existingCodes = (await _actorRelationTypeRepo.GetListAsync())
            .Select(x => x.Code)
            .ToHashSet();

        foreach (var rt in relationTypes)
        {
            if (!existingCodes.Contains(rt.Code))
            {
                await _actorRelationTypeRepo.InsertAsync(
                    new ActorRelationType(
                        _guidGenerator.Create(),
                        rt.Label,
                        true,
                        rt.IsBidirectional,
                        rt.Code,
                        rt.Description
                    ),
                    autoSave: true
                );

                _logger.LogInformation("Seeded ActorRelationType: {Code}", rt.Code);
            }
        }
    }

    private async Task SeedTerminalTypesAsync()
    {
        var terminalTypes = new[]
        {
            new
            {
                Name = "TPE",
                Description = "Terminal Point of Entry - Hardware payment terminal (Ingenico)",
                Category = "Hardware",
                SupportedOperations = "Payment Processing, Tokenization, Card Reader, PIN Entry",
                SecurityFeatures = "PIN Encryption, Secure Boot, Firmware Signing, EMV Certification",
                ConnectivityRequirements = "Ethernet, WiFi, Cellular",
                PowerRequirements = "DC 5V/2A, Rechargeable Battery",
                EnvironmentalRequirements = "0-50°C, 5-95% RH, IP54 Rating",
                ComplianceStandards = "PCI DSS Level 2, EMV Level 2, CE Marking"
            },
            new
            {
                Name = "SoftPOS",
                Description = "Software Point of Sale - Mobile device running payment app",
                Category = "Software",
                SupportedOperations = "Payment Processing, Contactless, QR Code, Mobile Wallet",
                SecurityFeatures = "App Sandboxing, Device Binding, Hardware Fingerprint, TLS Encryption",
                ConnectivityRequirements = "WiFi, Cellular Data",
                PowerRequirements = "Device Battery",
                EnvironmentalRequirements = "Device Operating Temperature Range",
                ComplianceStandards = "PCI DSS Level 3, EMV Level 3, App Store Guidelines"
            }
        };

        var existingNames = (await _terminalTypeRepo.GetListAsync())
            .Select(x => x.Name)
            .ToHashSet();

        foreach (var tt in terminalTypes)
        {
            if (!existingNames.Contains(tt.Name))
            {
                await _terminalTypeRepo.InsertAsync(
                    new TerminalType(
                        _guidGenerator.Create(),
                        tt.Name,
                        tt.Description,
                        tt.Category,
                        tt.SupportedOperations,
                        tt.SecurityFeatures,
                        tt.ConnectivityRequirements,
                        tt.PowerRequirements,
                        tt.EnvironmentalRequirements,
                        tt.ComplianceStandards,
                        true
                    ),
                    autoSave: true
                );

                _logger.LogInformation("Seeded TerminalType: {Name}", tt.Name);
            }
        }
    }

    private async Task SeedFatouratiSystemKeysAsync()
    {
        var seeds = new[]
        {
            new { AquereurId = "789", TypeCanal = "9", ModeId = "1", PlainKey = "***REMOVED***", Label = "Default 789/9/1" },
            new { AquereurId = "987", TypeCanal = "9", ModeId = "1", PlainKey = "***REMOVED***", Label = "Default 987/9/1" }
        };

        foreach (var seed in seeds)
        {
            // Always encrypt with the current protector so a deploy self-migrates existing rows
            // (e.g. legacy Data Protection blobs -> AES). Idempotent: re-running just re-encrypts.
            var encrypted = _fatouratiKeyProtector.Protect(seed.PlainKey);

            var existing = await _fatouratiSystemKeyRepo.FindByTripletAsync(seed.AquereurId, seed.TypeCanal, seed.ModeId);
            if (existing != null)
            {
                existing.EncryptedSecretKey = encrypted;
                existing.IsActive = true;
                await _fatouratiSystemKeyRepo.UpdateAsync(existing, autoSave: true);

                _logger.LogInformation(
                    "Re-encrypted FatouratiSystemKey for triplet ({Aquereur}/{TypeCanal}/{ModeID})",
                    seed.AquereurId, seed.TypeCanal, seed.ModeId);
                continue;
            }

            await _fatouratiSystemKeyRepo.InsertAsync(
                new FatouratiSystemKey(
                    _guidGenerator.Create(),
                    seed.AquereurId,
                    seed.TypeCanal,
                    seed.ModeId,
                    encrypted,
                    isActive: true,
                    label: seed.Label
                ),
                autoSave: true);

            _logger.LogInformation(
                "Seeded FatouratiSystemKey for triplet ({Aquereur}/{TypeCanal}/{ModeID})",
                seed.AquereurId, seed.TypeCanal, seed.ModeId);
        }
    }
}