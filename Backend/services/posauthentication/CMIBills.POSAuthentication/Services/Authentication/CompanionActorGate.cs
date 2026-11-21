using System;
using System.Threading.Tasks;
using CMIBills.POSAuthentication.Grpc.InBound.Servcies;
using CMIBills.POSAuthentication.Terminals;
using Microsoft.Extensions.Logging;

namespace CMIBills.POSAuthentication.Authentication
{
    /// <summary>The three answers "is this terminal still in service?" can have.</summary>
    public enum CompanionActorStatus
    {
        /// <summary>The Actor was resolved and is active.</summary>
        Enabled,

        /// <summary>The Actor was resolved and is DISABLED. The only state that refuses.</summary>
        Disabled,

        /// <summary>
        /// The Actor could NOT be resolved — MerchantConfiguration answered "no such actor", or the
        /// call failed. The control did not run.
        /// </summary>
        Unresolved
    }

    /// <summary>
    /// D2/D3. One definition of "is this terminal's companion Actor enabled", for the four places that
    /// ask: initiate-auth, complete-auth, and both legs of verify-reference enrolment.
    ///
    /// <para>
    /// <b>The decision, stated once and deliberately KEPT: fail OPEN, but never SILENTLY.</b>
    /// MerchantConfiguration owns <c>Actor.IsActive</c>, which is the source of truth for "this
    /// terminal is still in service". Every caller here reaches it over gRPC, so every caller has a
    /// third outcome besides yes and no: <i>could not ask</i>. Only a definitively-resolved
    /// <c>IsActive == false</c> refuses.
    /// </para>
    ///
    /// <para>
    /// <b>Why not fail closed.</b> The disabled-terminal control protects against a terminal that the
    /// back office has decommissioned continuing to transact. Making it fail closed converts every
    /// MerchantConfiguration outage — a restart, a network partition, a bad deploy of a DIFFERENT
    /// service — into a total field outage: not one terminal in the country could authenticate,
    /// re-enrol or take a payment until MC came back. That trades a narrow, back-office-visible risk
    /// (a decommissioned box, which the operator has physically taken back and whose sessions can be
    /// revoked directly) for a fleet-wide availability failure with a much larger blast radius, on a
    /// payment system whose terminals are the only way money moves. It is the wrong trade, it was made
    /// deliberately in E4, and this change does not reverse it.
    /// </para>
    ///
    /// <para>
    /// <b>What WAS wrong, and what this fixes.</b> The old shape was
    /// <c>disabled = actor != null &amp;&amp; !actor.IsActive</c> inside a try whose catch logged a
    /// warning. So the TRANSPORT failure was observable, but the <c>actor == null</c> case — MC
    /// answering "I have no such actor", which is exactly what a mis-provisioned or partially deleted
    /// terminal looks like — produced no log line at all: the control silently did not run and nothing
    /// anywhere recorded that it had not. That is the defect. Both unresolved branches now emit ONE
    /// warning-level security event naming the terminal, its code and its actor, so "the enabled check
    /// was skipped" is a thing an operator can alert on and count, rather than something that is only
    /// discoverable by reading this method.
    /// </para>
    /// </summary>
    public static class CompanionActorGate
    {
        /// <summary>
        /// Event name carried by the warning emitted when the check could not run. Stable so log-based
        /// alerting can key on it; asserted by the tests for the same reason.
        /// </summary>
        public const string CheckSkippedEvent = "TERMINAL_ENABLED_CHECK_SKIPPED";

        /// <summary>
        /// Resolves <paramref name="terminal"/>'s companion Actor and says which of the three states it
        /// is in. NEVER throws: a caller decides what to do with <see cref="CompanionActorStatus"/>,
        /// and every caller today refuses only on <see cref="CompanionActorStatus.Disabled"/>.
        /// </summary>
        /// <param name="merchantConfigService">The gRPC facade that owns the Actor lookup.</param>
        /// <param name="terminal">The row whose companion Actor is being resolved.</param>
        /// <param name="logger">Where the skipped-check security event goes.</param>
        /// <param name="stage">
        /// Where the check is running from ("initiate-auth", "complete-auth", "enrolment"), so a
        /// skipped-check warning says which control was the one that did not run.
        /// </param>
        public static async Task<CompanionActorStatus> ResolveAsync(
            MerchantConfigService merchantConfigService,
            Terminal terminal,
            ILogger logger,
            string stage)
        {
            if (terminal == null)
            {
                throw new ArgumentNullException(nameof(terminal));
            }

            try
            {
                // GetActorByIdAsync wraps gRPC faults as BusinessException, so the catch below has to be
                // catch-all rather than catch(RpcException) - and it must NOT rethrow, or fail-open
                // would quietly become fail-closed.
                var actor = await merchantConfigService.GetActorByIdAsync(terminal.ActorId);

                if (actor == null)
                {
                    LogCheckSkipped(logger, terminal, stage, "MerchantConfiguration returned no Actor", null);
                    return CompanionActorStatus.Unresolved;
                }

                return actor.IsActive ? CompanionActorStatus.Enabled : CompanionActorStatus.Disabled;
            }
            catch (Exception ex)
            {
                LogCheckSkipped(logger, terminal, stage, "the Actor lookup failed", ex);
                return CompanionActorStatus.Unresolved;
            }
        }

        private static void LogCheckSkipped(
            ILogger logger, Terminal terminal, string stage, string reason, Exception? ex)
        {
            logger.LogWarning(
                ex,
                "SECURITY {Event}: the disabled-terminal control did NOT run at {Stage} for terminal " +
                "{TerminalId} ({TerminalCode}, Actor {ActorId}) because {Reason}. FAILING OPEN - the " +
                "request continues as if the terminal were enabled.",
                CheckSkippedEvent, stage, terminal.Id, terminal.ExternalTerminalId, terminal.ActorId, reason);
        }
    }
}
