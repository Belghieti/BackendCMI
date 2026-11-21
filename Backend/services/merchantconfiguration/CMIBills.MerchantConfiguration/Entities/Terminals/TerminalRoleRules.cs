using System;
using Volo.Abp;

namespace CMIBills.MerchantConfiguration.Entities.Terminals
{
    /// <summary>
    /// MULTI-MERCHANT (ADR-008). The DERIVED terminal role, read off the row rather than stored:
    ///
    /// <code>
    ///     PdvId set,  no parent  -> STANDALONE   every terminal in production today
    ///     no PdvId,   no parent  -> HOST         the physical box; it bills for nobody
    ///     PdvId set,  parent set -> HOSTED       one merchant standing on a box
    /// </code>
    ///
    /// <para>
    /// This lives as a named helper rather than an inline test because the same question is asked from
    /// more than one place in this service, and because it is answered over gRPC STRINGS
    /// (<c>GetTerminalByCodeResponse</c>), where proto3 renders an absent value as <c>""</c> and a
    /// carelessly written check would read a blank as a real id. It is the exact rule the Payment
    /// service applies (<c>PaymentsAppService.IsHostRole</c>); the two are separate copies because the
    /// two services share no code, and they are kept identical on purpose.
    /// </para>
    /// </summary>
    public static class TerminalRoleRules
    {
        /// <summary>
        /// True when the row is a HOST: no parent terminal, and no PDV. An all-zeros GUID counts as "no
        /// PDV" because that is what an unset id looks like once it has been round-tripped through a
        /// string field.
        /// </summary>
        public static bool IsHost(string pdvId, string parentTerminalId)
        {
            return string.IsNullOrWhiteSpace(parentTerminalId)
                   && (string.IsNullOrWhiteSpace(pdvId)
                       || (Guid.TryParse(pdvId, out var pdv) && pdv == Guid.Empty));
        }

        /// <summary>
        /// The ONE coded refusal for "you named the box". Every catalogue read raises this same
        /// exception object rather than composing its own, so the code, the message and the two data
        /// keys cannot drift apart across the three entry points a TPE can arrive through.
        /// </summary>
        public static BusinessException HostHasNoCatalogue(object terminalId, string entityType)
        {
            return new BusinessException(
                code: MerchantConfigurationDomainErrorCodes.TerminalIsHost,
                message: "This terminal is a multi-merchant host and has no bill catalogue of its own; " +
                         "request the catalogue for one of the merchants standing on it.")
                .WithData("TerminalId", terminalId)
                .WithData("EntityType", entityType);
        }
    }
}
