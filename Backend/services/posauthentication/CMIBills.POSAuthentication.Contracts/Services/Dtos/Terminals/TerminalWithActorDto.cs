using CMIBills.POSAuthentication.Services.Dtos.Actors;
using CMIBills.POSAuthentication.Terminals;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CMIBills.POSAuthentication.Services.Dtos.Terminals
{
    public class TerminalWithActorDto
    {
        public TerminalDto Terminal { get; set; } = default!;
        public ActorDto Actor { get; set; } = default!;

        /// <summary>
        /// MULTI-MERCHANT (S3.3). The merchants sharing this box, when this entry is a
        /// <see cref="TerminalRole.Host"/>. Empty for every other row, which is every row in the
        /// fleet today.
        ///
        /// <para>
        /// The back-office list returns <b>one entry per physical box</b>: a Host appears once, with
        /// its merchants nested here, instead of the box and each of its merchants each counting as a
        /// separate terminal. The nesting is exactly one level deep — a hosted row can never itself be
        /// a host, because a hosted row has a parent and only a parent-less row can be a Host.
        /// </para>
        /// </summary>
        public List<TerminalWithActorDto> HostedTerminals { get; set; } = new();
    }


}
