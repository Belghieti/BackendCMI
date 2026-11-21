using System;
using System.Collections.Generic;
using CMIBills.POSAuthentication.Services.Dtos.Terminals;

namespace CMIBills.POSAuthentication.Terminals
{
    /// <summary>
    /// MULTI-MERCHANT (S3.3). The rule that turns a flat page of Terminals rows into one entry per
    /// physical box.
    ///
    /// <para>
    /// It lives in its own pure static class, next to <c>SortingSanitizer</c> and for the same reason:
    /// it is the part of the back-office list that carries a real decision, and it is worth being able
    /// to state that decision as a set of inputs and outputs rather than only through a paged endpoint
    /// with a gRPC hop in the middle.
    /// </para>
    /// </summary>
    public static class HostedTerminalGrouping
    {
        /// <summary>
        /// Folds every hosted row into its host and returns the entries that should be listed and
        /// counted.
        ///
        /// <para>
        /// A multi-merchant box is one Host row plus one row per merchant. Listed flat it counts three
        /// times and reads as three terminals, which is the whole reason this exists. Folded, the box
        /// appears once and its merchants hang off
        /// <see cref="TerminalWithActorDto.HostedTerminals"/>.
        /// </para>
        ///
        /// <para>
        /// A hosted row whose host is <b>not in the same set</b> — a filter excluded the host, or the
        /// page was reached by searching for that merchant — is <b>promoted</b> to the top level
        /// rather than dropped. Dropping it would be the worse of the two failures: searching for a
        /// merchant and getting an empty page looks exactly like the terminal not existing.
        /// </para>
        ///
        /// <para>
        /// Every input row comes back exactly once, either at the top level or nested, so the returned
        /// count is precisely the number of entries a caller will display. For a fleet in which every
        /// row is Standalone — which is every row today — this is the identity function, which is what
        /// keeps the Epic 0 recorded per-PDV counts where they were.
        /// </para>
        ///
        /// <para>
        /// Input order is preserved, at the top level and within each host's children, so the sort the
        /// caller asked for survives.
        /// </para>
        /// </summary>
        /// <param name="rows">
        /// The rows to fold. Mutated: a host in this set has its hosted children appended to it.
        /// </param>
        public static List<TerminalWithActorDto> GroupHostedUnderTheirHost(
            IReadOnlyList<TerminalWithActorDto> rows)
        {
            if (rows == null)
            {
                throw new ArgumentNullException(nameof(rows));
            }

            // Indexed by hand rather than with ToDictionary: a duplicate id should not turn a listing
            // into an exception, and last-one-wins is a harmless answer to a state that cannot occur
            // while Id is the primary key.
            var byTerminalId = new Dictionary<Guid, TerminalWithActorDto>(rows.Count);
            foreach (var row in rows)
            {
                byTerminalId[row.Terminal.Id] = row;
            }

            var topLevel = new List<TerminalWithActorDto>(rows.Count);

            foreach (var row in rows)
            {
                var hostId = row.Terminal.ParentTerminalId;

                if (hostId.HasValue &&
                    hostId.Value != row.Terminal.Id &&
                    byTerminalId.TryGetValue(hostId.Value, out var host))
                {
                    host.HostedTerminals.Add(row);
                    continue;
                }

                topLevel.Add(row);
            }

            return topLevel;
        }
    }
}
