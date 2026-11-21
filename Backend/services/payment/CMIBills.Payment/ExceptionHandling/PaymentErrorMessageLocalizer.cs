using System;
using System.Collections.Generic;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp;
using Volo.Abp.AspNetCore.ExceptionHandling;
using Volo.Abp.ExceptionHandling;
using Volo.Abp.Http;
using CMIBills.Payment.Localization;

namespace CMIBills.Payment.ExceptionHandling
{
    /// <summary>
    /// Gives a Payment error code the message that was written for it.
    ///
    /// <para>
    /// THE PROBLEM. F-19 set <c>SendExceptionsDetailsToClients = false</c>, so ABP replaces a
    /// BusinessException's message with a generic string unless it can LOCALIZE the code. ABP
    /// localizes by taking the segment before the first colon, matching it against a registered
    /// namespace, and then looking the WHOLE CODE up as the key. Payment registers the namespace
    /// "Payments", but not one of its 58 codes contains a colon - they are all
    /// <c>PAYMENT_SCREAMING_SNAKE</c> - so nothing ever matches and every refusal reaches the
    /// terminal as "An internal error occurred during your request!".
    /// </para>
    /// <para>
    /// Meanwhile 57 of those 58 codes DO have an entry in Localization/Payment/{en,fr,ar}.json. The
    /// messages were written, translated, and never once shown to anyone.
    /// </para>
    /// <para>
    /// WHY NOT JUST RENAME THE CODES. Prefixing them with <c>Payments:</c> would make ABP's rule fire,
    /// but the code is a WIRE CONTRACT - it is the <c>code</c> field terminals and the back office
    /// match on, and it is the key of PaymentErrorHttpStatusCodes. Renaming 58 of them to fix a
    /// message is a breaking change made for the convenience of the framework.
    /// </para>
    /// <para>
    /// WHAT THIS DOES INSTEAD. It decorates the converter: the inner one runs exactly as before, and
    /// if what comes back is the generic string for a code that HAS an entry in the Payment resource,
    /// the entry is used. Codes keep their names, the existing JSON starts working, and an unknown
    /// code still gets the generic string - this makes written messages visible, it does not invent
    /// messages or leak internal ones.
    /// </para>
    /// </summary>
    // Deliberately NOT ITransientDependency: conventional registration would add this as a
    // SECOND IExceptionToErrorInfoConverter and then inject it into itself. It is wired by
    // hand in CMIBillsPaymentModule.PostConfigureServices, which is the only place the
    // original descriptor is still available to wrap.
    public class PaymentErrorMessageLocalizer : IExceptionToErrorInfoConverter
    {
        private readonly IExceptionToErrorInfoConverter _inner;
        private readonly IStringLocalizer<PaymentResource> _localizer;
        private readonly ILogger<PaymentErrorMessageLocalizer> _logger;

        public PaymentErrorMessageLocalizer(
            IExceptionToErrorInfoConverter inner,
            IStringLocalizer<PaymentResource> localizer,
            ILogger<PaymentErrorMessageLocalizer> logger = null)
        {
            _inner = inner;
            _localizer = localizer;
            _logger = logger ?? NullLogger<PaymentErrorMessageLocalizer>.Instance;
        }

        /// <summary>
        /// The ASP.NET Core converter interface EXTENDS Volo.Abp.ExceptionHandling's, so both
        /// overloads exist. Only this one is ever called by the MVC pipeline; the bool overload is
        /// forwarded through the same localization so the two cannot answer differently.
        /// </summary>
        public RemoteServiceErrorInfo Convert(Exception exception, bool includeSensitiveDetails)
            => Localize(exception, _inner.Convert(exception, includeSensitiveDetails));

        public RemoteServiceErrorInfo Convert(Exception exception, Action<AbpExceptionHandlingOptions> options = null)
            => Localize(exception, _inner.Convert(exception, options));

        private RemoteServiceErrorInfo Localize(Exception exception, RemoteServiceErrorInfo info)
        {

            var code = (exception as IHasErrorCode)?.Code;
            if (code.IsNullOrWhiteSpace())
            {
                return info;
            }

            // Only step in where ABP gave up. If it produced a real message - because details are on,
            // because the exception is a UserFriendlyException, or because a code IS localizable -
            // that message wins and nothing here second-guesses it.
            if (!LooksGeneric(info.Message))
            {
                return info;
            }

            var localized = _localizer[code!];
            if (localized.ResourceNotFound)
            {
                _logger.LogDebug(
                    "PAYMENT_ERROR_MESSAGE_MISSING code={Code} - no entry in the Payment resource, " +
                    "so the client sees the generic message", code);
                return info;
            }

            info.Message = localized.Value;
            return info;
        }

        /// <summary>
        /// ABP's fallback message is itself localized, so it cannot be compared against one English
        /// string. It is asked for by key instead, and compared in whatever culture is in play.
        /// </summary>
        private bool LooksGeneric(string message)
        {
            if (message.IsNullOrWhiteSpace())
            {
                return true;
            }

            foreach (var key in GenericKeys)
            {
                var fallback = _localizer[key];
                if (!fallback.ResourceNotFound && string.Equals(message, fallback.Value, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return message == "An internal error occurred during your request!"
                   || message == "An internal error occurred during your request!".TrimEnd('!');
        }

        private static readonly IReadOnlyList<string> GenericKeys = new[]
        {
            "InternalServerErrorMessage",
        };
    }
}
