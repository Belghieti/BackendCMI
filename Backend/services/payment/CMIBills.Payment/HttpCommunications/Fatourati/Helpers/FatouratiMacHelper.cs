using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Services;
using CMIBills.Payment.Services.Dtos.HttpCommunications.Fatourati;
using CMIBills.Shared.Fatourati;

namespace CMIBills.Payment.HttpCommunications.Fatourati.Helpers
{
    /// <summary>
    /// Signs the three Fatourati requests. Two different method codes take part, on purpose (ADR-002): the
    /// secret is selected by <c>request.InternalPaymentMethod</c> — the platform's own code, which is how
    /// <c>FatouratiSystemKeys.ModeID</c> is keyed — while the hash covers <c>request.ModeID</c>, the wire code
    /// Fatourati reads off the envelope. One field cannot do both jobs: when it did, the same cash payment
    /// looked its key up as <c>3</c> on consultation and as <c>2</c> on confirmation.
    /// </summary>
    [RemoteService(IsEnabled = false)]
    public class FatouratiMacHelper : ApplicationService, IFatouratiMacHelper
    {
        private readonly IFatouratiSecretKeyResolver _secretKeyResolver;
        private readonly ILogger<FatouratiMacHelper> _logger;

        public FatouratiMacHelper(
            IFatouratiSecretKeyResolver secretKeyResolver,
            ILogger<FatouratiMacHelper> logger)
        {
            _secretKeyResolver = secretKeyResolver;
            _logger = logger;
        }

        public async Task<string> GenerateForGetImpayesAsync(GetImpayesRequest request, CancellationToken cancellationToken = default)
        {
            var secretKey = await _secretKeyResolver.ResolveAsync(
                request.AquereurID, request.TypeCanal, request.InternalPaymentMethod, cancellationToken);

            var sb = new StringBuilder();

            sb.Append(request.AquereurID);
            sb.Append(request.CanalID);

            foreach (var val in request.CreancierVals ?? Enumerable.Empty<CreancierVal>())
            {
                sb.Append(val.NomChamp);
                sb.Append(val.ValeurChamp);
            }

            sb.Append(request.CreanceID ?? "");
            sb.Append(request.CreancierID ?? "");
            sb.Append(request.DateServeur);
            sb.Append(request.ModeID);
            sb.Append(request.RefTxSysPmt);
            sb.Append(request.RefTxFatourati);
            sb.Append(request.TypeCanal);
            sb.Append(secretKey);

            return GenerateMD5Hash(sb.ToString());
        }

        public async Task<string> GenerateForSetAnnulationAsync(SetAnnulationRequest request, CancellationToken cancellationToken = default)
        {
            var secretKey = await _secretKeyResolver.ResolveAsync(
                request.AquereurID, request.TypeCanal, request.InternalPaymentMethod, cancellationToken);

            var concatenatedArticleIds = string.Concat(
                request.ListeArticlesSelectionnes?.Select(a => a.IdArticle) ?? Enumerable.Empty<string>()
            );

            var sb = new StringBuilder();
            sb.Append(request.AquereurID);
            sb.Append(request.CanalID);
            sb.Append(request.CodeAutorisation ?? "");
            sb.Append(request.CodeDevise ?? "");
            sb.Append(request.CodeReconciliation ?? "");
            sb.Append(request.CreanceID ?? "");
            sb.Append(request.CreancierID ?? "");
            sb.Append(request.DateServeur);
            sb.Append(request.EmpreintPaiement ?? "");
            sb.Append(concatenatedArticleIds);
            sb.Append(request.ModeID);
            sb.Append(request.MontantTotalTTC);
            sb.Append(request.RefTxSysPmt);
            sb.Append(request.RefTxFatourati);
            sb.Append(request.TypeCanal);
            sb.Append(secretKey);

            return GenerateMD5Hash(sb.ToString());
        }

        public async Task<string> GenerateForSetConfirmationAsync(SetConfirmationRequest request, CancellationToken cancellationToken = default)
        {
            var secretKey = await _secretKeyResolver.ResolveAsync(
                request.AquereurID, request.TypeCanal, request.InternalPaymentMethod, cancellationToken);

            var concatenatedArticleIds = string.Concat(
                request.ListeArticlesSelectionnes?.Select(a => a.IdArticle) ?? Enumerable.Empty<string>()
            );

            var sb = new StringBuilder();
            sb.Append(request.AquereurID);
            sb.Append(request.CanalID);
            sb.Append(request.CodeAutorisation ?? "");
            sb.Append(request.CodeDevise ?? "");
            sb.Append(request.CodeReconciliation ?? "");
            sb.Append(request.CreanceID ?? "");
            sb.Append(request.CreancierID ?? "");
            sb.Append(request.DateServeur);
            sb.Append(request.EmpreintPaiement ?? "");
            sb.Append(concatenatedArticleIds);
            sb.Append(request.ModeID);
            sb.Append(request.MontantTotalTTC);
            sb.Append(request.RefTxSysPmt);
            sb.Append(request.RefTxFatourati);
            sb.Append(request.TypeCanal);
            sb.Append(secretKey);

            return GenerateMD5Hash(sb.ToString());
        }

        private string GenerateMD5Hash(string input)
        {
            _logger.LogDebug("MD5 Input (raw): {Input}", input);

            using (var md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.UTF8.GetBytes(input);
                _logger.LogDebug("MD5 Input Bytes (UTF8): {Bytes}", BitConverter.ToString(inputBytes));

                byte[] hashBytes = md5.ComputeHash(inputBytes);
                _logger.LogDebug("MD5 Hash Bytes: {Bytes}", BitConverter.ToString(hashBytes));

                string hashBase64 = Convert.ToBase64String(hashBytes);
                _logger.LogDebug("MD5 Hash (Base64): {Hash}", hashBase64);

                return hashBase64;
            }
        }
    }
}
