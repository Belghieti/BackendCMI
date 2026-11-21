using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Terminals;

namespace CMIBills.POSAuthentication.Services.Dtos.Terminals
{
    public class CreateTerminalWithActorDto
    {
        // Actor Info
        public string ActorName { get; set; }
        public string ActorCode { get; set; }
        public string? ActorDescription { get; set; }
        public bool ActorIsActive { get; set; }

        // Terminal Info
        public Guid? PdvId { get; set; }
        public Guid? TerminalBrandId { get; set; }
        public Guid? TerminalModelId { get; set; }
        public Guid? TerminalOsId { get; set; }
        public Guid? TerminalTypeId { get; set; }
        public Guid? TerminalCapacityId { get; set; }
        public Guid? TerminalStatusId { get; set; }
        public string? TerminalTypeCode { get; set; }
        public string? SerialNumber { get; set; }
        public string ExternalTerminalId { get; set; }
        public DateTime? InstallationDate { get; set; }
        public DateTime? LastActivity { get; set; }
        public int? BatteryLevel { get; set; }
        public int? SignalStrength { get; set; }
        public double? Temperature { get; set; }
        public long? Uptime { get; set; }
        public DateTime? LastRebootTime { get; set; }
        public string? ConfigurationHash { get; set; }
        public string? Imprint { get; set; }
        public string? PublicKey { get; set; }
        public Guid? ParentActorId { get; set; }
        public string? MacAddress { get; set; }
        public string? IpAddress { get; set; }
        public string? BillGroupId { get; set; }

        // ===================================================================== MULTI-MERCHANT (S3.1)

        /// <summary>
        /// The host this terminal is hosted on, or null. Setting it is what makes the new row a
        /// <see cref="TerminalRole.Hosted"/> one: the field is brand new, so a non-null value can only
        /// ever have meant "host me on that box".
        ///
        /// <para>
        /// When it is set, <c>PdvId</c> is mandatory, <c>SerialNumber</c> must be empty — the hardware
        /// identity belongs to the host — and <c>TerminalTypeId</c> is overwritten with the host's.
        /// </para>
        /// </summary>
        public Guid? ParentTerminalId { get; set; }

        /// <summary>
        /// The role the caller intends this row to play. <b>Optional, and it is not stored anywhere</b>
        /// — the persisted row still says its own role through <c>PdvId</c> + <c>ParentTerminalId</c>
        /// (ADR-008). This field only says which of the three shapes the server should validate the
        /// request against, and it exists for exactly one of them.
        ///
        /// <list type="bullet">
        /// <item>
        /// <b>omitted</b> — the pre-multi-merchant contract, unchanged: Standalone if no parent was
        /// named, Hosted if one was.
        /// </item>
        /// <item>
        /// <b><see cref="TerminalRole.Host"/></b> — <b>must be stated explicitly.</b> "No PDV" cannot
        /// be allowed to mean "provision a box" on its own, because it already meant something else
        /// before this feature existed: the back office simply not sending one, which
        /// <c>TerminalManager</c> has always coerced to <c>Guid.Empty</c>. Reading that as a Host
        /// would turn every mis-filled create form into a merchant-less box, so the caller has to say
        /// so. A Host request must omit the PDV and the parent, and must carry the serial number.
        /// </item>
        /// <item>
        /// <b><see cref="TerminalRole.Standalone"/> / <see cref="TerminalRole.Hosted"/></b> — accepted
        /// and validated against the rest of the request, so a client that prefers to be explicit can
        /// be, and a contradiction (Hosted with no parent, Standalone with one) is rejected instead of
        /// being silently reinterpreted.
        /// </item>
        /// </list>
        /// </summary>
        public TerminalRole? Role { get; set; }
    }
}
