using CMIBills.Payment.Data.TimeoutConfigs;
using CMIBills.Payment.Entities.Payments;
using CMIBills.Payment.Entities.TimeoutConfigs;
using CMIBills.Payment.PaymentMethods;
using CMIBills.Payment.PaymentModes;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace CMIBills.Payment.Data;

public class PaymentDataSeeder : ITransientDependency
{
    private readonly ILogger<PaymentDataSeeder> _logger;
    private readonly ITimeoutConfigRepository _timeoutConfigRepository;
    private readonly IPaymentModeRepository _paymentModeRepository;
    private readonly IPaymentMethodRepository _paymentMethodRepository;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public PaymentDataSeeder(
        ILogger<PaymentDataSeeder> logger,
        ITimeoutConfigRepository timeoutConfigRepository,
        IPaymentModeRepository paymentModeRepository,
        IPaymentMethodRepository paymentMethodRepository,
        IUnitOfWorkManager unitOfWorkManager,
        IGuidGenerator guidGenerator)
    {
        _logger = logger;
        _timeoutConfigRepository = timeoutConfigRepository;
        _paymentModeRepository = paymentModeRepository;
        _paymentMethodRepository = paymentMethodRepository;
        _unitOfWorkManager = unitOfWorkManager;
        _guidGenerator = guidGenerator;
    }

    public async Task SeedAsync(Guid? tenantId = null)
    {
        _logger.LogInformation("Seeding data...");

        using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);

        await SeedDefaultTimeoutConfigAsync();
        await SeedPaymentModesAsync();
        await SeedPaymentMethodsAsync();

        await uow.CompleteAsync();
    }

    private async Task SeedDefaultTimeoutConfigAsync()
    {
        // Check if default config already exists
        var existingDefault = await _timeoutConfigRepository.FindDefaultAsync();
        if (existingDefault != null)
        {
            _logger.LogInformation("Default TimeoutConfig already exists with ID: {ConfigId}. Skipping seed.", existingDefault.Id);
            return;
        }

        _logger.LogInformation("Seeding default TimeoutConfig...");


        var defaultConfig = new TimeoutConfig(
            id: _guidGenerator.Create(),
            code: "DEFAULT",
            syncTimeoutSeconds: 30,
            syncRetriesNumber: 3,
            syncRetryDelayMs: 180000,
            asyncEnabled: true,
            asyncStepDelaysJson: "[0,60,180,600,3600,7200]",
            maxSyncConsultationRetries: 2,
            isEnabled: true,
            actorType: null,
            actorId: null,
            isDefault: true
        );

        await _timeoutConfigRepository.InsertAsync(defaultConfig, autoSave: true);

        _logger.LogInformation("Default TimeoutConfig seeded successfully with ID: {ConfigId}", defaultConfig.Id);
    }

    private async Task SeedPaymentModesAsync()
    {
        var paymentModes = new[]
        {
            new { Code = PaymentModeCodes.TPE_PUSH, Name = "TPE Push", Description = "Terminal payment push mode" },
            new { Code = PaymentModeCodes.EXTRACTIVE, Name = "Extractive", Description = "Extractive payment mode" },
            new { Code = PaymentModeCodes.DECLARATIVE, Name = "Declarative", Description = "Declarative payment mode" }
        };

        var existingCodes = (await _paymentModeRepository.GetListAsync())
            .Select(x => x.Code)
            .ToHashSet();

        foreach (var pm in paymentModes)
        {
            if (!existingCodes.Contains(pm.Code))
            {
                await _paymentModeRepository.InsertAsync(
                    new PaymentMode(
                        pm.Code,
                        true,
                        pm.Name,
                        pm.Description
                    ),
                    autoSave: true
                );

                _logger.LogInformation("Seeded PaymentMode: {Code}", pm.Code);
            }
        }
    }

    private async Task SeedPaymentMethodsAsync()
    {
        var paymentMethods = new[]
        {
            new
            {
                Code = PaymentMethodCodes.CARD,
                Name = "Carte Bancaire",
                Description = "Paiement par carte bancaire",
                Provider = "CMI",
                MinAmount = 1m,
                MaxAmount = 999999m,
                TransactionFee = 0m,
                SupportedCurrencies = "MAD",
                RequiredFields = "card_number,expiry_date,cvv",
                Configuration = "{}",
                ApiEndpoint = "https://api.cmi.ma/payment",
                TestMode = false,
                Priority = 1,
                IconUrl = "/icons/card.svg"
            },
            new
            {
                Code = PaymentMethodCodes.FATOURATI,
                Name = "QR Code Fatourati",
                Description = "Paiement par QR Code Fatourati",
                Provider = "Fatourati",
                MinAmount = 1m,
                MaxAmount = 999999m,
                TransactionFee = 0m,
                SupportedCurrencies = "MAD",
                RequiredFields = "qr_code",
                Configuration = "{}",
                ApiEndpoint = "https://api.fatourati.ma/payment",
                TestMode = false,
                Priority = 2,
                IconUrl = "/icons/qr-code.svg"
            },
            new
            {
                Code = PaymentMethodCodes.CASH,
                Name = "Espèces",
                Description = "Paiement en espèces",
                Provider = "Cash",
                MinAmount = 1m,
                MaxAmount = 999999m,
                TransactionFee = 0m,
                SupportedCurrencies = "MAD",
                RequiredFields = "amount",
                Configuration = "{}",
                ApiEndpoint = "test",
                TestMode = false,
                Priority = 3,
                IconUrl = "/icons/cash.svg"
            },
            new
            {
                Code = PaymentMethodCodes.CHEQUE,
                Name = "Chèque Bancaire",
                Description = "Paiement par chèque bancaire",
                Provider = "Bank",
                MinAmount = 100m,
                MaxAmount = 999999m,
                TransactionFee = 0m,
                SupportedCurrencies = "MAD",
                RequiredFields = "cheque_number,bank_name",
                Configuration = "{}",
                ApiEndpoint = "test",
                TestMode = false,
                Priority = 4,
                IconUrl = "/icons/cheque.svg"
            }
        };

        var existingCodes = (await _paymentMethodRepository.GetListAsync())
            .Select(x => x.Code)
            .ToHashSet();

        foreach (var pm in paymentMethods)
        {
            if (!existingCodes.Contains(pm.Code))
            {
                await _paymentMethodRepository.InsertAsync(
                    new PaymentMethod(
                        _guidGenerator.Create(),
                        pm.Name,
                        pm.Code,
                        pm.Description,
                        pm.Provider,
                        true,
                        pm.MinAmount,
                        pm.MaxAmount,
                        pm.TransactionFee,
                        pm.SupportedCurrencies,
                        pm.RequiredFields,
                        pm.Configuration,
                        pm.ApiEndpoint,
                        pm.TestMode,
                        pm.Priority,
                        pm.IconUrl
                    ),
                    autoSave: true
                );

                _logger.LogInformation("Seeded PaymentMethod: {Code} - {Name}", pm.Code, pm.Name);
            }
        }
    }
}