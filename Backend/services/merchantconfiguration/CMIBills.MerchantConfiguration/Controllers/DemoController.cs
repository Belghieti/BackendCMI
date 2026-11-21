using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using System.Text.Json;

namespace CMIBills.MerchantConfiguration.Controllers;

[Route("api/merchant-configuration/demo")]
[Area(MerchantConfigurationRemoteServiceConsts.ModuleName)]
[RemoteService(Name = MerchantConfigurationRemoteServiceConsts.RemoteServiceName)]
public class DemoController : AbpController
{
    // F-50/F-58: anonymous demo/hello removed (de-exposed). Authorized variant kept below.
    
    [HttpGet]
    [Route("hello-authorized")]
    [Authorize]
    public async Task<string> HelloWorldAuthorized()
    {
        return await Task.FromResult("Hello World (Authorized)!");
    }

    ///// <summary>
    ///// 📄 GET - Récupère la configuration TPE complète depuis le fichier JSON
    ///// URL: GET /api/merchant-configuration/demo/tpe-config
    ///// </summary>
    //[HttpGet]
    //[Route("tpe-config")]
    //public async Task<IActionResult> GetTpeConfigurationAsync()
    //{
    //    try
    //    {
    //        var resourcePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "tpe_payment_config_mock.json");
            
    //        if (System.IO.File.Exists(resourcePath))
    //        {
    //            var jsonContent = await System.IO.File.ReadAllTextAsync(resourcePath);
    //            // Parse pour retourner un objet JSON valide
    //            var jsonObject = JsonSerializer.Deserialize<object>(jsonContent);
    //            return Ok(jsonObject);
    //        }
    //        else
    //        {
    //            return NotFound(new { error = "Fichier JSON non trouvé", path = resourcePath });
    //        }
    //    }
    //    catch (Exception ex)
    //    {
    //        return BadRequest(new { error = "Erreur lors de la lecture", message = ex.Message });
    //    }
    //}

    ///// <summary>
    ///// ✏️ PUT - Modifie la configuration TPE complète
    ///// URL: PUT /api/merchant-configuration/demo/tpe-config
    ///// </summary>
    //[HttpPut]
    //[Route("tpe-config")]
    //public async Task<IActionResult> UpdateTpeConfigurationAsync([FromBody] object newConfiguration)
    //{
    //    try
    //    {
    //        var resourcePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "tpe_payment_config_mock.json");
            
    //        // Sérialise la nouvelle configuration
    //        var jsonContent = JsonSerializer.Serialize(newConfiguration, new JsonSerializerOptions 
    //        { 
    //            WriteIndented = true 
    //        });
            
    //        await System.IO.File.WriteAllTextAsync(resourcePath, jsonContent);
            
    //        return Ok(new { 
    //            message = "Configuration TPE mise à jour avec succès",
    //            updatedAt = DateTime.Now,
    //            path = resourcePath
    //        });
    //    }
    //    catch (Exception ex)
    //    {
    //        return BadRequest(new { error = "Erreur lors de la mise à jour", message = ex.Message });
    //    }
    //}

    ///// <summary>
    ///// 🔍 Diagnostic - Vérifie l'état du système TPE
    ///// URL: GET /api/merchant-configuration/demo/diagnostic
    ///// </summary>
    //[HttpGet]
    //[Route("diagnostic")]
    //public async Task<IActionResult> GetTpeDiagnosticAsync()
    //{
    //    try
    //    {
    //        var resourcePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "tpe_payment_config_mock.json");
    //        var resourceExists = System.IO.File.Exists(resourcePath);
            
    //        var diagnostic = new {
    //            status = "operational",
    //            resourcePath = resourcePath,
    //            fileExists = resourceExists,
    //            serverTime = DateTime.Now,
    //            machineName = Environment.MachineName,
    //            fileSize = resourceExists ? new FileInfo(resourcePath).Length : 0,
    //            message = "🔍 Diagnostic du système TPE Configuration"
    //        };
            
    //        return Ok(diagnostic);
    //    }
    //    catch (Exception ex)
    //    {
    //        return BadRequest(new { error = "Erreur diagnostic", message = ex.Message });
    //    }
    //}
}