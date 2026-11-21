namespace CMIBills.MerchantConfiguration
{
    /// <summary>
    /// Business error codes (Domain.Shared). Kept as stable string codes so callers/localization
    /// can map them without depending on message text.
    /// </summary>
    public static class MerchantConfigurationDomainErrorCodes
    {
        /// <summary>
        /// A MenuLine was written with a PaymentModeCode that is not NULL and not one of the known
        /// payment mode codes (TPE_PUSH / EXTRACTIVE / DECLARATIVE).
        /// </summary>
        public const string InvalidMenuLinePaymentModeCode = "MerchantConfiguration:MenuLine:InvalidPaymentModeCode";

        /// <summary>
        /// An ActorMenuLine override was created for an (ActorId, MenuLineId) pair that already has a
        /// live (non-deleted) row. The pair is unique per the sparse override table.
        /// </summary>
        public const string DuplicateActorMenuLine = "MerchantConfiguration:ActorMenuLine:Duplicate";

        /// <summary>
        /// The data-driven (PDV × mode) authentication requirement resolved for the request was NOT
        /// satisfied — either the terminal session or the operator (user) login required by the
        /// configured <c>ActorPaymentModes.AuthRequirement</c> (surfaced via vw_terminal_configuration2)
        /// is missing. Mapped to a unified HTTP 401 in <c>CMIBillsMerchantConfigurationModule</c>,
        /// mirroring the Payment service's PAYMENT_AUTH_REQUIREMENT_NOT_SATISFIED.
        /// </summary>
        public const string AuthRequirementNotSatisfied = "MerchantConfiguration:Auth:RequirementNotSatisfied";

        /// <summary>
        /// Refused, and the caller is told WHICH factor to obtain. Additive: an anonymous caller and
        /// any client that does not know these still get AuthRequirementNotSatisfied, and all three
        /// answer the same 401, so no deployed TPE changes behaviour until it chooses to.
        /// </summary>
        public const string UserAuthRequired = "MerchantConfiguration:Auth:UserAuthRequired";

        /// <summary>The device is provisioned but its session lapsed - re-login silently, do not prompt the operator.</summary>
        public const string TerminalSessionExpired = "MerchantConfiguration:Auth:TerminalSessionExpired";

        /// <summary>
        /// MULTI-MERCHANT (E8/S8.3, ADR-008). A catalogue read named a HOST terminal — the physical box
        /// several merchants share. A box has no PDV and therefore no bill group, so there is no
        /// catalogue to resolve for it. Refused explicitly rather than answered with an empty list: an
        /// empty catalogue is indistinguishable from "this merchant has no bills", and would send the
        /// operator looking for a missing bill-group assignment that is correctly absent. The way past
        /// it is to name one of the merchants standing on the box.
        /// </summary>
        public const string TerminalIsHost = "MerchantConfiguration:Terminal:IsHost";

        /// <summary>
        /// D16. A configuration read named a terminal that has no row in
        /// <c>vw_terminal_configuration2</c>. Mapped to HTTP 404 in
        /// <c>CMIBillsMerchantConfigurationModule</c>: "this terminal does not exist" is not an
        /// authorization outcome, and reporting it as one (ABP's default 403 for any
        /// <c>IBusinessException</c>) told a correctly-authenticated terminal that its own id was
        /// forbidden. Safe as a 404 because both routes that raise it sit behind
        /// <c>[RequireActorAccess]</c> with <c>TerminalCallerRule.SelfOnly</c>: a terminal session can
        /// only ever reach them for its OWN id, so the status reveals nothing it does not already know.
        /// The message carries no id — see <c>TerminalConfigurationAppService.TerminalNotFound</c>.
        /// </summary>
        public const string TerminalNotFound = "MerchantConfiguration:Terminal:NotFound";

        /// <summary>
        /// S1.2 — the merchant a catalogue call would transact as cannot be derived from the terminal's own
        /// row: no <c>PdvId</c>, a PDV that no longer exists, a PDV with no <c>ParentActorId</c>, or a parent
        /// actor with no <c>Code</c>. The terminal row is mis-provisioned; the request is not retryable as
        /// sent, so it is a 400 rather than an authorization verdict. Deliberately distinct from
        /// <see cref="TerminalIsHost"/> (a box legitimately has no PDV and is refused earlier, for being a box).
        /// </summary>
        public const string PdvOwnerNotResolved = "MerchantConfiguration:Terminal:PdvOwnerNotResolved";

        /// <summary>
        /// S1.4 — the deprecated <c>OperatorCode</c> on a catalogue request disagrees with the operator DERIVED
        /// from the named terminal's PDV, on a node configured to refuse rather than to record.
        ///
        /// <para>
        /// Raised only when <c>MerchantConfiguration:MultiMerchant:RejectDeprecatedOperatorCodeMismatch</c> is
        /// true. With the flag off — the default, and the shape every deployed caller runs against — the same
        /// disagreement is logged as <c>S1.4</c> and the DERIVED value is used. Either way the client's value is
        /// never transacted with: the flag decides whether a disagreeing caller is told, not which merchant
        /// signs. Mirrors Payment's <c>PAYMENT_OPERATOR_CODE_MISMATCH</c>.
        /// </para>
        /// </summary>
        public const string OperatorCodeMismatch = "MerchantConfiguration:Terminal:OperatorCodeMismatch";

        /// <summary>
        /// A gRPC lookup named an operator that does not exist — by <c>Code</c>, by merchant code, or
        /// by the <c>ActorId</c> a PDV's <c>ParentActorId</c> points at.
        ///
        /// <para>
        /// This is the code behind the QA incident of 2026-09-09: PDV <c>1488000001</c> holds
        /// <c>3fa85f64-5717-4562-b3fc-2c963f66afa6</c> — Swagger's default example GUID — as its
        /// <c>ParentActorId</c>, so the lookup found nothing. What CMI's client received was HTTP 500
        /// with <c>"code": null</c> and a doubly-encoded stringified exception. With this code on the
        /// trailer, the same condition arrives as a NotFound that names itself.
        /// </para>
        /// </summary>
        public const string OperatorNotFound = "MerchantConfiguration:Operator:NotFound";

        /// <summary>A gRPC lookup named a PDV that does not exist, by code or by id.</summary>
        public const string PdvNotFound = "MerchantConfiguration:Pdv:NotFound";

        /// <summary>
        /// A gRPC request carried an id that is not a well-formed GUID. Distinct from the NotFound
        /// codes on purpose: the caller sent something malformed rather than something absent, and the
        /// two need different fixes.
        /// </summary>
        public const string MalformedIdentifier = "MerchantConfiguration:Request:MalformedIdentifier";

        /// <summary>A gRPC request left a field empty that the call cannot proceed without.</summary>
        public const string MissingRequiredField = "MerchantConfiguration:Request:MissingRequiredField";

        // ── The remaining "this row does not exist" answers on the gRPC surface ──────────────────
        // One code per entity rather than a single NOT_FOUND, because the caller's next move differs:
        // a missing biller is a catalogue problem, a missing terminal type is a provisioning problem,
        // and a missing form means the bill cannot be paid at all.

        /// <summary>A gRPC lookup named a biller that does not exist.</summary>
        public const string BillerNotFound = "MerchantConfiguration:Biller:NotFound";

        /// <summary>A gRPC lookup named a bill that does not exist.</summary>
        public const string BillNotFound = "MerchantConfiguration:Bill:NotFound";

        /// <summary>A gRPC lookup named an actor that does not exist.</summary>
        public const string ActorNotFound = "MerchantConfiguration:Actor:NotFound";

        /// <summary>A gRPC lookup named an actor type that does not exist.</summary>
        public const string ActorTypeNotFound = "MerchantConfiguration:ActorType:NotFound";

        /// <summary>No active form is attached to the bill, so it cannot be filled in or paid.</summary>
        public const string FormNotFound = "MerchantConfiguration:Form:NotFound";

        /// <summary>A gRPC lookup named a terminal type that does not exist.</summary>
        public const string TerminalTypeNotFound = "MerchantConfiguration:TerminalType:NotFound";

        /// <summary>
        /// The user's access tree could not be produced — the user has no assignment, or the actors it
        /// points at are gone. Reported as NotFound because there is nothing to return, not because
        /// the caller did anything wrong.
        /// </summary>
        public const string AccessTreeNotResolved = "MerchantConfiguration:UserAccess:TreeNotResolved";

        /// <summary>
        /// No active <c>FatouratiSystemKeys</c> row for the (acquirer, canal, mode) triple. Kept
        /// distinct from the other NotFounds because the fix is a data one — create the key row — and
        /// because ADR-002 changed which vocabulary that <c>ModeID</c> is written in.
        /// </summary>
        public const string FatouratiSystemKeyNotFound = "MerchantConfiguration:FatouratiSystemKey:NotFound";

        /// <summary>
        /// This service failed while answering, for a reason the caller cannot fix and must not be
        /// told the detail of (F-19). It is a real <c>Internal</c>, and it carries a code so a caller
        /// can at least tell "MerchantConfiguration broke" from "MerchantConfiguration refused me",
        /// which is precisely the distinction that was missing when every refusal looked like a crash.
        /// </summary>
        public const string InternalFailure = "MerchantConfiguration:InternalFailure";

        /// <summary>
        /// The caller tried to act on an actor outside its accessible scope.
        ///
        /// <para>
        /// Raised by the BULK writes that <c>[RequireActorAccess]</c> cannot express — it resolves one
        /// entity or one argument, and <c>DeleteByIdsAsync</c> takes a list while <c>DeleteAllAsync</c>
        /// takes a filter. Deliberately left unmapped so it answers ABP's default 403: unlike most of
        /// this file, this one genuinely IS an authorization verdict.
        /// </para>
        /// </summary>
        public const string ActorAccessDenied = "MerchantConfiguration:Actor:AccessDenied";
    }
}
