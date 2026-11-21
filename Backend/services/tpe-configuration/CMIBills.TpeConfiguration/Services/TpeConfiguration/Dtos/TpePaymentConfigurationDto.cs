using System.Collections.Generic;

namespace CMIBills.TpeConfiguration.TpeConfiguration.Dtos
{
    /// <summary>
    /// DTO pour la configuration de paiement TPE
    /// </summary>
    public class TpePaymentConfigurationDto
    {
        /// <summary>
        /// Identifiant de la configuration
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// Nom de la configuration
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Version de la configuration
        /// </summary>
        public string Version { get; set; }

        /// <summary>
        /// Paramètres de configuration
        /// </summary>
        public Dictionary<string, object> Settings { get; set; }

        /// <summary>
        /// Méthodes de paiement supportées
        /// </summary>
        public List<string> SupportedPaymentMethods { get; set; }

        /// <summary>
        /// Devises supportées
        /// </summary>
        public List<string> SupportedCurrencies { get; set; }

        /// <summary>
        /// Configuration des terminaux
        /// </summary>
        public TerminalConfigurationDto TerminalConfiguration { get; set; }
    }

    /// <summary>
    /// DTO pour la configuration des terminaux
    /// </summary>
    public class TerminalConfigurationDto
    {
        /// <summary>
        /// Type de terminal
        /// </summary>
        public string TerminalType { get; set; }

        /// <summary>
        /// Modèle du terminal
        /// </summary>
        public string TerminalModel { get; set; }

        /// <summary>
        /// Configuration réseau
        /// </summary>
        public NetworkConfigurationDto NetworkConfiguration { get; set; }

        /// <summary>
        /// Configuration de sécurité
        /// </summary>
        public SecurityConfigurationDto SecurityConfiguration { get; set; }
    }

    /// <summary>
    /// DTO pour la configuration réseau
    /// </summary>
    public class NetworkConfigurationDto
    {
        /// <summary>
        /// Adresse IP du serveur
        /// </summary>
        public string ServerIp { get; set; }

        /// <summary>
        /// Port du serveur
        /// </summary>
        public int ServerPort { get; set; }

        /// <summary>
        /// Timeout de connexion
        /// </summary>
        public int ConnectionTimeout { get; set; }
    }

    /// <summary>
    /// DTO pour la configuration de sécurité
    /// </summary>
    public class SecurityConfigurationDto
    {
        /// <summary>
        /// Clé de chiffrement
        /// </summary>
        public string EncryptionKey { get; set; }

        /// <summary>
        /// Algorithme de chiffrement
        /// </summary>
        public string EncryptionAlgorithm { get; set; }

        /// <summary>
        /// Certificat SSL
        /// </summary>
        public string SslCertificate { get; set; }
    }
}
