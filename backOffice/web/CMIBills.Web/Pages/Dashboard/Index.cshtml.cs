using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;
using CMIBills.POSAuthentication.Terminals;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using CMIBills.MerchantConfiguration.PointsOfServices;
using CMIBills.MerchantConfiguration.Services.Dtos.PointsOfServices;
using CMIBills.MerchantConfiguration.Operators;
using CMIBills.MerchantConfiguration.Services.Dtos.Operators;
using CMIBills.Payment.Payments;
using CMIBills.Payment.Services.Dtos.Payments;

namespace CMIBills.Web.Pages.Dashboard;

public class IndexModel : AbpPageModel
{
    private readonly ITerminalsAppService _terminalsAppService;
    private readonly IPointsOfServicesAppService _pointsOfServicesAppService;
    private readonly IOperatorsAppService _operatorsAppService;
    private readonly IPaymentsAppService _paymentsAppService;

    public long TotalTerminals { get; private set; }
    public long TotalPointsOfServices { get; private set; }
    public long TotalOperators { get; private set; }
    public long TotalTransactions { get; private set; }
    public List<TransactionData> Last7DaysTransactions { get; private set; }
    
    // Variations par rapport à la veille
    public double TerminalsVariation { get; private set; }
    public double PointsOfServicesVariation { get; private set; }
    public double OperatorsVariation { get; private set; }
    public double TransactionsVariation { get; private set; } = new();

    public IndexModel(
        ITerminalsAppService terminalsAppService,
        IPointsOfServicesAppService pointsOfServicesAppService,
        IOperatorsAppService operatorsAppService,
        IPaymentsAppService paymentsAppService)
    {
        _terminalsAppService = terminalsAppService;
        _pointsOfServicesAppService = pointsOfServicesAppService;
        _operatorsAppService = operatorsAppService;
        _paymentsAppService = paymentsAppService;
    }

    public async Task OnGetAsync()
    {
        var terminals = await _terminalsAppService.GetTerminalsWithActorsAsync(new GetTerminalsWithActorsInput { MaxResultCount = 1 });
        TotalTerminals = terminals.TotalCount;

        var pdvs = await _pointsOfServicesAppService.GetListWithActorAsync(new GetPointsOfServiceWithActorInput { MaxResultCount = 1 });
        TotalPointsOfServices = pdvs.TotalCount;

        var Operators = await _operatorsAppService.GetListWithActorAsync(new GetOperatorsWithActorInput { MaxResultCount = 1 });
        TotalOperators = Operators.TotalCount;

        // Get payment history for last 7 days
        await LoadTransactionData();
        
        // Calculer les variations (simulation pour l'instant - à remplacer par de vraies données historiques)
        await CalculateVariations();
    }

    private async Task LoadTransactionData()
    {
        try
        {
            // Get payment history for last 7 days
            var endDate = DateTime.Now;
            var startDate = endDate.AddDays(-7);

            // Use GetListAsync which is designed for administrative access (no terminal context required)
            var paymentHistory = await _paymentsAppService.GetListAsync(new GetPaymentsInput
            {
                MaxResultCount = 1000 // Get more data to calculate daily stats
            });
           

            // Filter payments from last 7 days (since GetPaymentsInput doesn't support date filtering)
            var recentPayments = paymentHistory.Items
                .Where(p => p.CreationTime >= startDate && p.CreationTime <= endDate)
                .ToList();

            TotalTransactions = recentPayments.Count;

            // Group transactions by day and calculate success rate
            var dailyStats = recentPayments
                .GroupBy(p => p.CreationTime.Date)
                .Select(g => new TransactionData
                {
                    Date = g.Key,
                    TransactionCount = g.Count(),
                    SuccessCount = g.Count(p => p.PaymentStatus == "Completed" || p.PaymentStatus == "Success"),
                    TotalAmount = g.Sum(p => p.TotalAmount)
                })
                .OrderBy(x => x.Date)
                .ToList();

            // Fill missing days with zero values
            for (int i = 0; i < 7; i++)
            {
                var date = endDate.AddDays(-6 + i).Date;
                var existing = dailyStats.FirstOrDefault(d => d.Date == date);
                if (existing == null)
                {
                    dailyStats.Add(new TransactionData
                    {
                        Date = date,
                        TransactionCount = 0,
                        SuccessCount = 0,
                        TotalAmount = 0
                    });
                }
            }

            Last7DaysTransactions = dailyStats.OrderBy(x => x.Date).ToList();
            
            // Debug logs
            Logger.LogInformation("[Dashboard] Loaded {Count} transaction data points", Last7DaysTransactions.Count);
            foreach (var item in Last7DaysTransactions)
            {
                Logger.LogInformation("[Dashboard] Date: {Date}, Transactions: {Count}, Success: {Success}, Rate: {Rate}%", 
                    item.Date.ToString("yyyy-MM-dd"), item.TransactionCount, item.SuccessCount, item.SuccessRate);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error loading transaction data for dashboard");
            // Initialize with empty data if there's an error
            Last7DaysTransactions = new List<TransactionData>();
        }
    }
    
    private async Task CalculateVariations()
    {
        try
        {
            // Calculer les variations basées sur les vraies données historiques
            await CalculateTerminalsVariation();
            await CalculatePointsOfServicesVariation();
            await CalculateOperatorsVariation();
            await CalculateTransactionsVariation();
            
            Logger.LogInformation("[Dashboard] Variations calculées - Terminaux: {Terminals}%, PDV: {PDV}%, Operators: {Operators}%, Transactions: {Transactions}%", 
                TerminalsVariation, PointsOfServicesVariation, OperatorsVariation, TransactionsVariation);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error calculating variations for dashboard");
            // Valeurs par défaut en cas d'erreur
            TerminalsVariation = 0;
            PointsOfServicesVariation = 0;
            OperatorsVariation = 0;
            TransactionsVariation = 0;
        }
    }
    
    private async Task CalculateTerminalsVariation()
    {
        try
        {
            // Récupérer les terminaux créés aujourd'hui et hier
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);
            
            // Récupérer tous les terminaux pour analyser les dates de création
            var allTerminals = await _terminalsAppService.GetTerminalsWithActorsAsync(new GetTerminalsWithActorsInput { MaxResultCount = 1000 });
            
            // Compter les terminaux créés aujourd'hui et hier
            var todayCount = allTerminals.Items.Count(t => t.Terminal.CreationTime.Date == today);
            var yesterdayCount = allTerminals.Items.Count(t => t.Terminal.CreationTime.Date == yesterday);
            
            if (yesterdayCount > 0)
            {
                TerminalsVariation = Math.Round(((double)(todayCount - yesterdayCount) / yesterdayCount) * 100, 1);
            }
            else if (todayCount > 0)
            {
                TerminalsVariation = 100; // 100% d'augmentation si hier = 0 et aujourd'hui > 0
            }
            else
            {
                TerminalsVariation = 0; // Pas de variation si aucun terminal créé
            }
            
            Logger.LogInformation("[Dashboard] Terminals variation - Today: {Today}, Yesterday: {Yesterday}, Variation: {Variation}%", 
                todayCount, yesterdayCount, TerminalsVariation);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error calculating terminals variation");
            TerminalsVariation = 0;
        }
    }
    
    private async Task CalculatePointsOfServicesVariation()
    {
        try
        {
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);
            
            // Récupérer tous les PDV pour analyser les dates de création
            var allPdvs = await _pointsOfServicesAppService.GetListWithActorAsync(new GetPointsOfServiceWithActorInput { MaxResultCount = 1000 });
            
            // Compter les PDV créés aujourd'hui et hier
            var todayCount = allPdvs.Items.Count(p => p.CreationTime.Date == today);
            var yesterdayCount = allPdvs.Items.Count(p => p.CreationTime.Date == yesterday);
            
            if (yesterdayCount > 0)
            {
                PointsOfServicesVariation = Math.Round(((double)(todayCount - yesterdayCount) / yesterdayCount) * 100, 1);
            }
            else if (todayCount > 0)
            {
                PointsOfServicesVariation = 100; // 100% d'augmentation si hier = 0 et aujourd'hui > 0
            }
            else
            {
                PointsOfServicesVariation = 0; // Pas de variation si aucun PDV créé
            }
            
            Logger.LogInformation("[Dashboard] PointsOfServices variation - Today: {Today}, Yesterday: {Yesterday}, Variation: {Variation}%", 
                todayCount, yesterdayCount, PointsOfServicesVariation);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error calculating points of services variation");
            PointsOfServicesVariation = 0;
        }
    }
    
    private async Task CalculateOperatorsVariation()
    {
        try
        {
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);
            
            // Récupérer tous les operators pour analyser les dates de création
            var allOperators = await _operatorsAppService.GetListWithActorAsync(new GetOperatorsWithActorInput { MaxResultCount = 1000 });
            
            // Compter les operators créés aujourd'hui et hier
            var todayCount = allOperators.Items.Count(o => o.CreationTime.Date == today);
            var yesterdayCount = allOperators.Items.Count(o => o.CreationTime.Date == yesterday);
            
            if (yesterdayCount > 0)
            {
                OperatorsVariation = Math.Round(((double)(todayCount - yesterdayCount) / yesterdayCount) * 100, 1);
            }
            else if (todayCount > 0)
            {
                OperatorsVariation = 100; // 100% d'augmentation si hier = 0 et aujourd'hui > 0
            }
            else
            {
                OperatorsVariation = 0; // Pas de variation si aucun operator créé
            }
            
            Logger.LogInformation("[Dashboard] Operators variation - Today: {Today}, Yesterday: {Yesterday}, Variation: {Variation}%", 
                todayCount, yesterdayCount, OperatorsVariation);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error calculating operators variation");
            OperatorsVariation = 0;
        }
    }
    
    private async Task CalculateTransactionsVariation()
    {
        try
        {
            // Utiliser les vraies données de transactions des 7 derniers jours
            if (Last7DaysTransactions != null && Last7DaysTransactions.Count >= 2)
            {
                var todayTransactions = Last7DaysTransactions.LastOrDefault()?.TransactionCount ?? 0;
                var yesterdayTransactions = Last7DaysTransactions[Last7DaysTransactions.Count - 2]?.TransactionCount ?? 0;
                
                if (yesterdayTransactions > 0)
                {
                    TransactionsVariation = Math.Round(((double)(todayTransactions - yesterdayTransactions) / yesterdayTransactions) * 100, 1);
                }
                else
                {
                    TransactionsVariation = todayTransactions > 0 ? 100 : 0;
                }
            }
            else
            {
                // Si pas de données historiques, pas de variation
                TransactionsVariation = 0;
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error calculating transactions variation");
            TransactionsVariation = 0;
        }
    }
}

public class TransactionData
{
    [System.Text.Json.Serialization.JsonPropertyName("date")]
    public DateTime Date { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("transactionCount")]
    public int TransactionCount { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("successCount")]
    public int SuccessCount { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("totalAmount")]
    public decimal TotalAmount { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("successRate")]
    public double SuccessRate => TransactionCount > 0 ? (double)SuccessCount / TransactionCount * 100 : 0;
}


