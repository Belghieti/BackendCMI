namespace CMIBills.POSAuthentication.Terminals
{
    /// <summary>
    /// What a terminal row IS, in the multi-merchant model — <b>derived, never stored</b>.
    ///
    /// <para>
    /// There is no <c>TerminalRole</c> column and there must never be one (ADR-008): the two columns
    /// <c>PdvId</c> and <c>ParentTerminalId</c> already state the answer, and a stored copy would be
    /// a second source of truth free to drift from them. The database says the same thing through
    /// the CHECK constraint <c>CK_Terminals_ParentTerminalId_PdvId_Role</c>; this enum is only how
    /// C# reads it.
    /// </para>
    ///
    /// <para>
    /// It is deliberately unrelated to <c>TerminalTypes</c> and to <c>IsSoftPos</c>. Those describe
    /// the hardware and the client flow; this describes who the row bills for. A hosted terminal on
    /// an Ingenico is both "Hosted" and "TPE", and neither answer constrains the other.
    /// </para>
    ///
    /// <para>
    /// The values are not persisted anywhere, so the numbers carry no compatibility obligation — but
    /// they are pinned rather than implicit so that a reordering cannot quietly change a serialized
    /// payload if one is ever added.
    /// </para>
    /// </summary>
    public enum TerminalRole
    {
        /// <summary>
        /// <c>PdvId NOT NULL</c>, <c>ParentTerminalId NULL</c>.
        /// One box, one merchant — every terminal in the fleet before multi-merchant existed.
        /// It authenticates for itself and takes the money for itself.
        /// </summary>
        Standalone = 0,

        /// <summary>
        /// <c>PdvId NULL</c>, <c>ParentTerminalId NULL</c>.
        /// The physical box in a multi-merchant deployment. It owns the hardware identity, the
        /// session token and the single ntfy topic, and it has <b>no merchant of its own</b> — which
        /// is exactly what the null <c>PdvId</c> says. The payment path rejects it: a Host
        /// authenticates, it never settles.
        /// </summary>
        Host = 1,

        /// <summary>
        /// <c>PdvId NOT NULL</c>, <c>ParentTerminalId NOT NULL</c>.
        /// One merchant on a host. It never authenticates and holds no keys; it is named per request
        /// by its terminal code and validated against the authenticated host through
        /// <c>ParentTerminalId</c>. This is the row that takes the money.
        /// </summary>
        Hosted = 2
    }
}
