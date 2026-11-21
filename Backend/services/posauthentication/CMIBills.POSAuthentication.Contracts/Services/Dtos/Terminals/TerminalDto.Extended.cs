using System;
using System.Collections.Generic;

namespace CMIBills.POSAuthentication.Terminals
{
    public class TerminalDto : TerminalDtoBase
    {
        //Write your custom code here...

        public string ExternalTerminalId { get; set; }
        public string BillGroupID { get; set; }

        /// <summary>
        /// Whether this terminal is a SoftPOS (a phone) rather than a physical device. Derived at
        /// creation from the terminal type and immutable after, so it is read-only here - but it WAS
        /// invisible: the back office could not tell a SoftPOS from a physical terminal, and it drives
        /// the SoftPOS login path and the session <c>clientType</c>. Exposed on the read DTO so the
        /// value that governs those flows can at least be seen. (Mapped by convention from the entity.)
        /// </summary>
        public bool IsSoftPos { get; set; }

        /// <summary>
        /// MULTI-MERCHANT (S3.1). The host this terminal is hosted on, or null for a Standalone
        /// terminal and for a Host. Mapped by convention from the entity.
        /// </summary>
        public Guid? ParentTerminalId { get; set; }

        /// <summary>
        /// MULTI-MERCHANT (S3.1). What this row IS, computed by the domain from <c>PdvId</c> +
        /// <c>ParentTerminalId</c> and never stored (ADR-008). Exposed because the caller cannot
        /// reliably derive it from this DTO: <see cref="TerminalDtoBase.PdvId"/> is a non-nullable
        /// <c>Guid</c>, so a Host — whose merchant really is NULL — arrives here as the all-zero Guid,
        /// which is indistinguishable from the pre-existing "the back office sent no PDV" drift.
        /// Branch on this, not on PdvId.
        /// </summary>
        public TerminalRole Role { get; set; }

        /// <summary>
        /// MULTI-MERCHANT (S3.3). The merchants standing on this box, when this entry is a
        /// <see cref="TerminalRole.Host"/>. Empty for every other row - and for every row in the
        /// fleet today.
        ///
        /// <para>
        /// Populated on exactly two reads. The LIST read (S3.3), which is the read that had the
        /// defect - a three-merchant box used to arrive as four separate terminals there - and
        /// <c>verify-reference</c> in its box shape (S4.1), where it carries back the merchants the
        /// enrolling box just had validated, in the order it declared them. It stays empty on
        /// <c>GetAsync</c>, <c>CreateAsync</c>, <c>UpdateAsync</c> and on the hosted-terminal
        /// endpoints, none of which ever double-counted anything and none of which should pay for a
        /// second query. The authoritative per-box read is <c>GET /terminals/{hostId}/hosted</c>.
        /// </para>
        ///
        /// <para>
        /// Exactly one level deep: a hosted row has a parent, and only a parent-less row can be a
        /// Host, so a merchant can never itself carry merchants.
        /// </para>
        /// </summary>
        public List<TerminalDto> HostedTerminals { get; set; } = new();
    }
}
