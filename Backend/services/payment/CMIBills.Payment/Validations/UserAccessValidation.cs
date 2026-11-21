using System.Text.Json;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;

namespace CMIBills.Payment.Validations
{
    //public class UserAccessValidation : ITransientDependency
    //{
    //    private readonly ICurrentUser _currentUser;
    //    private readonly ILogger<UserAccessValidation> _logger;
    //    private readonly IHttpContextAccessor _httpContextAccessor;

    //    public UserAccessValidation(
    //        ICurrentUser currentUser,
    //        ILogger<UserAccessValidation> logger,
    //        IHttpContextAccessor httpContextAccessor)
    //    {
    //        _currentUser = currentUser;
    //        _logger = logger;
    //        _httpContextAccessor = httpContextAccessor;
    //    }


        

    //    /// <summary>
    //    /// Gets the actual user ID - works for both regular auth and DualAuth scenarios
    //    /// </summary>
    //    private Guid? GetActualUserId()
    //    {

    //        // First, check if we have a user_id claim (injected by DualAuth)
    //        var userIdClaim = _httpContextAccessor.HttpContext?.User.FindFirst("user_id")?.Value;

    //        if (!string.IsNullOrEmpty(userIdClaim) && Guid.TryParse(userIdClaim, out var userId))
    //        {
    //            _logger.LogDebug("Using user_id from claim: {UserId}", userId);
    //            return userId;
    //        }

    //        // Fallback to ICurrentUser.Id (for regular authentication)
    //        if (_currentUser.Id.HasValue)
    //        {
    //            _logger.LogDebug("Using user_id from ICurrentUser: {UserId}", _currentUser.Id.Value);
    //            return _currentUser.Id.Value;
    //        }

    //        _logger.LogWarning("No user_id found in claims or ICurrentUser");
    //        return null;
    //    }

    //    public void ValidateOperatorAccess(string operatorCode)
    //    {
    //        if (string.IsNullOrWhiteSpace(operatorCode))
    //        {
    //            throw new BusinessException("Payment:InvalidOperatorCode")
    //                .WithData("OperatorCode", operatorCode);
    //        }

    //        var userId = GetActualUserId();
    //        if (!userId.HasValue)
    //        {
    //            throw new BusinessException("Payment:UserIdNotFound")
    //                .WithData("Message", "User ID not found in authentication context");
    //        }

    //        var userOperators = GetUserOperators();

    //        // If empty array, user has no operator access
    //        if (!userOperators.Any())
    //        {
    //            _logger.LogWarning(
    //                "User {UserId} has no operator access. Attempted to access operator: {OperatorCode}",
    //                userId.Value, operatorCode);

    //            throw new BusinessException("Payment:NoOperatorAccess")
    //                .WithData("OperatorCode", operatorCode)
    //                .WithData("UserId", userId.Value);
    //        }

    //        // Check if user has access to this specific operator
    //        if (!userOperators.Contains(operatorCode, StringComparer.OrdinalIgnoreCase))
    //        {
    //            _logger.LogWarning(
    //                "User {UserId} attempted to access unauthorized operator: {OperatorCode}. Allowed operators: {AllowedOperators}",
    //                userId.Value, operatorCode, string.Join(", ", userOperators));

    //            throw new BusinessException("Payment:UnauthorizedOperatorAccess")
    //                .WithData("OperatorCode", operatorCode)
    //                .WithData("AllowedOperators", string.Join(", ", userOperators))
    //                .WithData("UserId", userId.Value);
    //        }

    //        _logger.LogDebug(
    //            "User {UserId} has valid access to operator: {OperatorCode}",
    //            userId.Value, operatorCode);
    //    }

    //    public void ValidatePdvAccess(string pdvCode)
    //    {
    //        if (string.IsNullOrWhiteSpace(pdvCode))
    //        {
    //            throw new BusinessException("Payment:InvalidPdvCode")
    //                .WithData("PdvCode", pdvCode);
    //        }

    //        var userId = GetActualUserId();
    //        if (!userId.HasValue)
    //        {
    //            throw new BusinessException("Payment:UserIdNotFound")
    //                .WithData("Message", "User ID not found in authentication context");
    //        }

    //        var userPdvs = GetUserPdvs();

    //        if (!userPdvs.Any())
    //        {
    //            _logger.LogWarning(
    //                "User {UserId} has no PDV access. Attempted to access PDV: {PdvCode}",
    //                userId.Value, pdvCode);

    //            throw new BusinessException("Payment:NoPdvAccess")
    //                .WithData("PdvCode", pdvCode)
    //                .WithData("UserId", userId.Value);
    //        }

    //        if (!userPdvs.Contains(pdvCode, StringComparer.OrdinalIgnoreCase))
    //        {
    //            _logger.LogWarning(
    //                "User {UserId} attempted to access unauthorized PDV: {PdvCode}. Allowed PDVs: {AllowedPdvs}",
    //                userId.Value, pdvCode, string.Join(", ", userPdvs));

    //            throw new BusinessException("Payment:UnauthorizedPdvAccess")
    //                .WithData("PdvCode", pdvCode)
    //                .WithData("AllowedPdvs", string.Join(", ", userPdvs))
    //                .WithData("UserId", userId.Value);
    //        }

    //        _logger.LogDebug(
    //            "User {UserId} has valid access to PDV: {PdvCode}",
    //            userId.Value, pdvCode);
    //    }

    //    public void ValidateTerminalAccess(string terminalCode)
    //    {
    //        if (string.IsNullOrWhiteSpace(terminalCode))
    //        {
    //            throw new BusinessException("Payment:InvalidTerminalCode")
    //                .WithData("TerminalCode", terminalCode);
    //        }

    //        var userId = GetActualUserId();
    //        if (!userId.HasValue)
    //        {
    //            throw new BusinessException("Payment:UserIdNotFound")
    //                .WithData("Message", "User ID not found in authentication context");
    //        }

    //        var userTerminals = GetUserTerminals();

    //        if (!userTerminals.Any())
    //        {
    //            _logger.LogWarning(
    //                "User {UserId} has no terminal access. Attempted to access terminal: {TerminalCode}",
    //                userId.Value, terminalCode);

    //            throw new BusinessException("Payment:NoTerminalAccess")
    //                .WithData("TerminalCode", terminalCode)
    //                .WithData("UserId", userId.Value);
    //        }

    //        if (!userTerminals.Contains(terminalCode, StringComparer.OrdinalIgnoreCase))
    //        {
    //            _logger.LogWarning(
    //                "User {UserId} attempted to access unauthorized terminal: {TerminalCode}. Allowed terminals: {AllowedTerminals}",
    //                userId.Value, terminalCode, string.Join(", ", userTerminals));

    //            throw new BusinessException("Payment:UnauthorizedTerminalAccess")
    //                .WithData("TerminalCode", terminalCode)
    //                .WithData("AllowedTerminals", string.Join(", ", userTerminals))
    //                .WithData("UserId", userId.Value);
    //        }

    //        _logger.LogDebug(
    //            "User {UserId} has valid access to terminal: {TerminalCode}",
    //            userId.Value, terminalCode);
    //    }

    //    public void ValidateFullAccess(string operatorCode, string pdvCode, string terminalCode)
    //    {
    //        ValidateOperatorAccess(operatorCode);
    //        ValidatePdvAccess(pdvCode);
    //        ValidateTerminalAccess(terminalCode);
    //    }

    //    // Helper methods to parse claims
    //    private List<string> GetUserOperators()
    //    {
    //        var claim = _currentUser.FindClaim("user_operators");
    //        if (claim == null)
    //        {
    //            var userId = GetActualUserId();
    //            _logger.LogDebug("User {UserId} has no user_operators claim", userId);
    //            return new List<string>();
    //        }

    //        try
    //        {
    //            var operators = JsonSerializer.Deserialize<List<string>>(claim.Value);
    //            return operators ?? new List<string>();
    //        }
    //        catch (JsonException ex)
    //        {
    //            var userId = GetActualUserId();
    //            _logger.LogError(ex, "Failed to deserialize user_operators claim for user {UserId}", userId);
    //            return new List<string>();
    //        }
    //    }

    //    private List<string> GetUserPdvs()
    //    {
    //        var claim = _currentUser.FindClaim("user_pdvs");
    //        if (claim == null)
    //        {
    //            var userId = GetActualUserId();
    //            _logger.LogDebug("User {UserId} has no user_pdvs claim", userId);
    //            return new List<string>();
    //        }

    //        try
    //        {
    //            var pdvs = JsonSerializer.Deserialize<List<string>>(claim.Value);
    //            return pdvs ?? new List<string>();
    //        }
    //        catch (JsonException ex)
    //        {
    //            var userId = GetActualUserId();
    //            _logger.LogError(ex, "Failed to deserialize user_pdvs claim for user {UserId}", userId);
    //            return new List<string>();
    //        }
    //    }

    //    private List<string> GetUserTerminals()
    //    {
    //        var claim = _currentUser.FindClaim("user_terminals");
    //        if (claim == null)
    //        {
    //            var userId = GetActualUserId();
    //            _logger.LogDebug("User {UserId} has no user_terminals claim", userId);
    //            return new List<string>();
    //        }

    //        try
    //        {
    //            var terminals = JsonSerializer.Deserialize<List<string>>(claim.Value);
    //            return terminals ?? new List<string>();
    //        }
    //        catch (JsonException ex)
    //        {
    //            var userId = GetActualUserId();
    //            _logger.LogError(ex, "Failed to deserialize user_terminals claim for user {UserId}", userId);
    //            return new List<string>();
    //        }
    //    }

    //    // Public helper methods to get access lists (for UI or other purposes)
    //    public List<string> GetAllowedOperators() => GetUserOperators();
    //    public List<string> GetAllowedPdvs() => GetUserPdvs();
    //    public List<string> GetAllowedTerminals() => GetUserTerminals();
    //    public Guid? GetUserId() => GetActualUserId();
    //}
}