using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Newtonsoft.Json;
using CMIBills.TpeConfiguration.TpeConfiguration.Dtos;

namespace CMIBills.TpeConfiguration.Controllers
{
    /// <summary>
    /// Contrôleur simple pour la configuration TPE
    /// Lit et retourne le fichier JSON de configuration
    /// </summary>
    [ApiController]
    [Route("api/tpe-configuration")]
    public class TpeConfigurationController : ControllerBase
    {
        /// <summary>
        /// Récupère la configuration TPE complète
        /// </summary>
        /// <returns>Configuration TPE au format JSON</returns>
        [HttpGet]
        public async Task<IActionResult> GetConfigurationAsync()
        {
            try
            {
                // Lire le fichier JSON de configuration
                var filePath = Path.Combine(AppContext.BaseDirectory, "Resources", "tpe_payment_config_mock.json");

                if (!System.IO.File.Exists(filePath))
                {
                    return NotFound(new {
                        status = "error",
                        message = "Fichier de configuration TPE non trouvé"
                    });
                }

                var jsonContent = await System.IO.File.ReadAllTextAsync(filePath);

                // Retourner le contenu brut du fichier comme string
                return Content(jsonContent, "application/json");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new {
                    status = "error",
                    message = "Erreur lors de la lecture de la configuration TPE",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Met à jour la configuration TPE via string JSON
        /// </summary>
        /// <param name="jsonContent">Contenu JSON de la configuration TPE</param>
        /// <returns>Résultat de la mise à jour</returns>
        [HttpPost]
        public async Task<IActionResult> UpdateConfigurationAsync([FromBody] object jsonContent)
        {
            try
            {
                // Sauvegarder le JSON directement dans le fichier
                var filePath = Path.Combine(AppContext.BaseDirectory, "Resources", "tpe_payment_config_mock.json");

                // Utiliser System.Text.Json pour sérialiser (plus fiable)
                var jsonString = System.Text.Json.JsonSerializer.Serialize(jsonContent, new System.Text.Json.JsonSerializerOptions
                {
                    WriteIndented = true
                });
                await System.IO.File.WriteAllTextAsync(filePath, jsonString);

                return Ok(new {
                    status = "success",
                    message = "Configuration TPE mise à jour avec succès"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new {
                    status = "error",
                    message = "Erreur lors de la mise à jour de la configuration TPE",
                    error = ex.Message
                });
            }
        }



        /// <summary>
        /// Récupère les informations de santé de l'API
        /// </summary>
        /// <returns>Statut de santé</returns>
        [HttpGet("health")]
        public async Task<IActionResult> HealthAsync()
        {
            return Ok(new { 
                status = "healthy", 
                service = "TPE Configuration API",
                version = "1.0.0",
                timestamp = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")
            });
        }
    }
}