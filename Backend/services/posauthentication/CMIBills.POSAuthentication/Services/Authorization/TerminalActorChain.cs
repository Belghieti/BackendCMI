using System;
using System.Collections.Generic;
using CMIBills.POSAuthentication.Terminals;

namespace CMIBills.POSAuthentication.Services.Authorization
{
    /// <summary>
    /// MULTI-MERCHANT (S3.6). The actor ids a Terminal row belongs to, in one place.
    ///
    /// <para>
    /// <b>Why this is the whole ancestry.</b> MerchantConfiguration resolves the same chain over the
    /// same physical table — <c>EfCoreTerminalActorHierarchyRepository</c> projects
    /// <c>(ActorId, PdvId, ParentActorId)</c> into its <c>TerminalActorHierarchy</c> record and
    /// <c>ActorAccessResolver</c> intersects exactly those three ids with the caller's anchors. The
    /// Terminals table is owned by THIS service, so POSAuthentication can answer the same question
    /// from its own rows: no gRPC hop, and no second definition of what a terminal's chain is.
    /// Despite its name <c>ParentActorId</c> is the terminal's actor-hierarchy parent (its operator),
    /// not its host — the host link is <c>ParentTerminalId</c> and is deliberately NOT part of the
    /// upward chain.
    /// </para>
    ///
    /// <para>
    /// <b>The case this exists for.</b> A Host has a NULL <c>PdvId</c> — it bills for nobody — so its
    /// chain is exactly {its own actor, its operator}. The operator id is therefore the ONLY thing
    /// that keeps a back-office user assigned to operator A off a box belonging to operator B, which
    /// is precisely the horizontal access hole S3.6 closes.
    /// </para>
    /// </summary>
    public static class TerminalActorChain
    {
        /// <summary>
        /// The actor ids this row can be reached through: itself, its merchant (null on a Host), and
        /// its operator.
        ///
        /// <para>
        /// <c>Guid.Empty</c> is dropped rather than returned. It is the pre-existing "the back office
        /// sent no value" drift on both <c>PdvId</c> and <c>ParentActorId</c> (recorded by
        /// <c>TerminalCreateWithActorCharacterizationTests</c>), and an empty Guid in the chain would
        /// match an empty Guid in a malformed anchor claim and grant access on two absent values
        /// being equal.
        /// </para>
        /// </summary>
        public static IReadOnlyList<Guid> Of(Terminal terminal)
        {
            if (terminal == null)
            {
                throw new ArgumentNullException(nameof(terminal));
            }

            var chain = new List<Guid>(3);

            Add(chain, terminal.ActorId);
            Add(chain, terminal.PdvId);
            Add(chain, terminal.ParentActorId);

            return chain;
        }

        private static void Add(List<Guid> chain, Guid? actorId)
        {
            if (actorId.HasValue && actorId.Value != Guid.Empty && !chain.Contains(actorId.Value))
            {
                chain.Add(actorId.Value);
            }
        }
    }
}
