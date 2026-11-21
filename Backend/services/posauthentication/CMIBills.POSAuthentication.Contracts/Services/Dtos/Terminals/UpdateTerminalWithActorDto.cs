using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Services.Dtos.Terminals
{
    public class UpdateTerminalWithActorDto
    {
        // Actor Info
        public Guid ActorId { get; set; }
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
        public string SerialNumber { get; set; }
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

        /// <summary>
        /// MULTI-MERCHANT (S3.2). Present so that a client which round-trips the whole terminal can
        /// send the value back unchanged — and so that an attempt to <i>change</i> it is answered with
        /// <c>POSAuth:Terminal:ParentTerminalIdIsImmutable</c> rather than being quietly dropped by a
        /// DTO that has no such field.
        ///
        /// <para>
        /// Together with <c>PdvId</c> and <c>ExternalTerminalId</c> this is one of the three columns
        /// that decide what a row IS. Letting the generic update touch any of them would let a live
        /// box change role underneath an authenticated session. Re-homing a merchant is the explicit
        /// detach/attach pair on <c>…/hosted/{hostedId}</c>, which says so out loud.
        /// </para>
        /// </summary>
        public Guid? ParentTerminalId { get; set; }
    }
}
