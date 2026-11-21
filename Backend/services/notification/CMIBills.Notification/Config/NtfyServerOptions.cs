namespace CMIBills.Notification.Config;

/// <summary>
/// Configuration du serveur ntfy
/// </summary>
public class NtfyServerOptions
{
    /// <summary>
    /// URL de base du serveur ntfy
    /// </summary>
    public string BaseUrl { get; set; } = "http://192.168.88.131:8066";
    
    /// <summary>
    /// Topic par défaut pour les notifications
    /// </summary>
    public string DefaultTopic { get; set; } = "cmibills-notifications";

    public bool EnableAuth { get; set; } = false;

    public string Username { get; set; } = "";

    public string Password { get; set; } = "";
}
