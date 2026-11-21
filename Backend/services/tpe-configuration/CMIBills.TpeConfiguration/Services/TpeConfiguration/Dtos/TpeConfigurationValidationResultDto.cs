using System.Collections.Generic;

namespace CMIBills.TpeConfiguration.TpeConfiguration.Dtos
{
    /// <summary>
    /// DTO pour le résultat de validation d'une configuration TPE
    /// </summary>
    public class TpeConfigurationValidationResultDto
    {
        /// <summary>
        /// Indique si la configuration est valide
        /// </summary>
        public bool IsValid { get; set; }

        /// <summary>
        /// Liste des erreurs de validation
        /// </summary>
        public List<string> Errors { get; set; } = new List<string>();

        /// <summary>
        /// Liste des avertissements
        /// </summary>
        public List<string> Warnings { get; set; } = new List<string>();

        /// <summary>
        /// Message de validation
        /// </summary>
        public string Message { get; set; }
    }
}
