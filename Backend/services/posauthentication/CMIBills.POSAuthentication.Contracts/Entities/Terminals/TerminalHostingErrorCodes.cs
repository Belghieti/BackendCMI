namespace CMIBills.POSAuthentication.Terminals
{
    /// <summary>
    /// The <c>BusinessException</c> codes the multi-merchant terminal lifecycle raises (Epic 3).
    ///
    /// <para>
    /// They are collected here rather than inlined because the create path and the attach path enforce
    /// several of the same rules and must answer with the same code — a back office that has learned
    /// "this merchant is already on this box" from one route must recognise it from the other. The
    /// pre-existing terminal codes (<c>POSAuth:Terminal:DuplicateExternalId</c> and friends) stay where
    /// they are: they are pinned verbatim by the Epic 0 characterization tests and moving them would be
    /// a contract change dressed up as a refactor.
    /// </para>
    ///
    /// <para>
    /// The values are the wire contract. The Epic 3 tests deliberately spell each literal out again
    /// instead of referencing these constants, so that renaming one here fails the test rather than
    /// silently changing what clients receive.
    /// </para>
    /// </summary>
    public static class TerminalHostingErrorCodes
    {
        private const string Prefix = "POSAuth:Terminal:";

        // ------------------------------------------------------------------ create-time role shape

        /// <summary>A Host is the box itself and has no merchant; it must not name a PDV.</summary>
        public const string HostCannotHaveMerchant = Prefix + "HostCannotHaveMerchant";

        /// <summary>A Host is the top of the hierarchy; it cannot itself be hosted.</summary>
        public const string HostCannotHaveParent = Prefix + "HostCannotHaveParent";

        /// <summary>A Host owns the hardware identity, so it must carry the box's serial number.</summary>
        public const string HostSerialNumberRequired = Prefix + "HostSerialNumberRequired";

        /// <summary>Role was declared Hosted but no host was named.</summary>
        public const string HostedParentRequired = Prefix + "HostedParentRequired";

        /// <summary>Role was declared Standalone yet a host was named — a contradiction, not a hint.</summary>
        public const string StandaloneCannotHaveParent = Prefix + "StandaloneCannotHaveParent";

        /// <summary>A hosted row exists to bill for one merchant, so the PDV is mandatory.</summary>
        public const string HostedMerchantRequired = Prefix + "HostedMerchantRequired";

        /// <summary>The hardware identity belongs to the host; a hosted row carries no serial.</summary>
        public const string HostedSerialNumberNotAllowed = Prefix + "HostedSerialNumberNotAllowed";

        /// <summary>The named host does not exist (or has been deleted).</summary>
        public const string ParentNotFound = Prefix + "ParentNotFound";

        /// <summary>The named parent exists but is not a Host, so it cannot carry hosted terminals.</summary>
        public const string ParentIsNotAHost = Prefix + "ParentIsNotAHost";

        /// <summary>
        /// One merchant may appear at most once on a given box. Mirrors the database's
        /// <c>IX_Terminals_ParentTerminalId_PdvId_Active</c>; this is the friendly half of the pair.
        /// </summary>
        public const string DuplicateHostedMerchant = Prefix + "DuplicateHostedMerchant";

        // -------------------------------------------------------------------------- immutability

        /// <summary>A terminal's merchant is fixed at creation (S3.2).</summary>
        public const string PdvIdIsImmutable = Prefix + "PdvIdIsImmutable";

        /// <summary>A terminal's CMI code is fixed at creation (S3.2).</summary>
        public const string ExternalTerminalIdIsImmutable = Prefix + "ExternalTerminalIdIsImmutable";

        /// <summary>
        /// A terminal's host is fixed at creation. Moving a merchant between boxes is the explicit
        /// detach/attach pair, never a field on the generic update (S3.2 / S3.6).
        /// </summary>
        public const string ParentTerminalIdIsImmutable = Prefix + "ParentTerminalIdIsImmutable";

        /// <summary>A hosted row's terminal type is inherited from its host and is read-only (S3.1).</summary>
        public const string HostedTerminalTypeIsInherited = Prefix + "HostedTerminalTypeIsInherited";

        // ------------------------------------------------------------------------ delete / attach

        /// <summary>A host still carrying merchants cannot be deleted (S3.4).</summary>
        public const string HostHasHostedTerminals = Prefix + "HostHasHostedTerminals";

        /// <summary>The terminal to attach is itself a Host; a box cannot be hosted on a box (S3.6).</summary>
        public const string HostCannotBeHosted = Prefix + "HostCannotBeHosted";

        /// <summary>The terminal to attach already belongs to a different host (S3.6).</summary>
        public const string AlreadyHostedElsewhere = Prefix + "AlreadyHostedElsewhere";

        /// <summary>The terminal to detach is not hosted on the host named in the route (S3.6).</summary>
        public const string NotHostedOnThisHost = Prefix + "NotHostedOnThisHost";

        /// <summary>
        /// A terminal being attached still owns an ntfy topic and the notification service could not be
        /// asked to take it away (S3.6 / ADR-002).
        ///
        /// <para>
        /// This refuses the attach rather than logging and carrying on, and that is deliberate: a box
        /// holds exactly ONE WebSocket, so a hosted row that kept its own topic is a topic nothing
        /// subscribes to and pushes that vanish with no error anywhere. A back office told "try again"
        /// is recoverable; a silently two-topic box is not.
        /// </para>
        /// </summary>
        public const string HostedTopicRemovalFailed = Prefix + "HostedTopicRemovalFailed";

        // ---------------------------------------------------------------------------- key material

        /// <summary>
        /// D1. The authenticated re-key endpoint was pointed at a HOSTED row. A merchant on someone
        /// else's box holds no key pair and no hardware identity - the box does - so there is nothing
        /// here to re-key and the request names the wrong row rather than being merely unnecessary.
        /// </summary>
        public const string HostedTerminalHasNoKeyPair = Prefix + "HostedTerminalHasNoKeyPair";

        // ----------------------------------------------------------------------- device resolution

        /// <summary>
        /// A lookup by terminal code alone matched several live rows and the caller named no device.
        ///
        /// <para>
        /// A SoftPOS merchant holds ONE CMI terminal code and runs N phones under it, one
        /// <c>Terminals</c> row each, told apart by <c>SerialNumber</c>. So the code identifies the
        /// merchant, not the device, and a caller that means a particular phone has to say which.
        /// </para>
        ///
        /// <para>
        /// This refuses instead of returning the first match, and the distinction matters more than it
        /// looks. The paths that resolve a terminal by code go on to pick the Fatourati signing key,
        /// bind an enrolment public key and attribute a payment; answering any of them with an
        /// arbitrary sibling is silently wrong on a money path, and silently wrong in a way that
        /// changes between calls because the row order is not stable. A caller told
        /// "name the device" is fixable; a payment settled against the wrong row is not.
        /// </para>
        ///
        /// <para>
        /// Sent over gRPC as <c>FAILED_PRECONDITION</c> - the request is well formed and the terminal
        /// exists, but the caller has not supplied enough to identify one.
        /// </para>
        /// </summary>
        public const string AmbiguousCode = Prefix + "AmbiguousCode";

        /// <summary>
        /// The terminal code is already in use by a different merchant.
        ///
        /// <para>
        /// Several rows may share a CMI terminal code, but only when they are devices of the SAME
        /// point of service. This is the invariant that keeps a shared code resolvable: the acquirer
        /// identity is derived by walking <c>terminal code -&gt; row -&gt; PdvId -&gt; PDV.ParentActorId
        /// -&gt; Actor.Code</c>, and that walk only gives one answer if every row behind the code
        /// agrees on the PDV. Let two merchants share a code and the same payment could be signed
        /// with either one's Fatourati key and settled to either one's account, decided by which row
        /// a query happened to return.
        /// </para>
        ///
        /// <para>
        /// The database cannot express this - it is a condition across sibling rows, not a tuple - so
        /// it is enforced here on the only route that creates terminals, and asserted by the
        /// pre-flight audit for rows that arrive any other way.
        /// </para>
        /// </summary>
        public const string SharedCodeBelongsToAnotherMerchant = Prefix + "SharedCodeBelongsToAnotherMerchant";

        // ------------------------------------------------------------------------ SoftPOS capability

        /// <summary>
        /// A SoftPOS terminal was created on a point of service that does not accept SoftPOS.
        ///
        /// <para>
        /// What says a PDV accepts SoftPOS is that it HAS a <c>SoftPosMerchantCode</c> - the
        /// acquirer-issued code it accepts under. There is no separate flag, because a SoftPOS
        /// terminal has nothing to transact under without one, so the code IS the capability.
        /// </para>
        ///
        /// <para>
        /// Also raised when the PDV cannot be read at all, or when a SoftPOS terminal names no PDV.
        /// This gate fails CLOSED: refusing a back-office create costs a retry, while letting one
        /// through provisions a terminal that cannot legally transact and fails later, further away.
        /// </para>
        /// </summary>
        public const string PdvDoesNotAcceptSoftPos = Prefix + "PdvDoesNotAcceptSoftPos";
    }
}
