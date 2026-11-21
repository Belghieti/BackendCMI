namespace CMIBills.MerchantConfiguration.Billers
{
    /// <summary>
    /// What a Biller row actually IS. Both kinds are stored in the same table, and until now nothing
    /// said which was which.
    ///
    /// <para>
    /// <b>Extractive</b> is a creditor in the Fatourati sense — a water company, a tax office. Its
    /// bills are debts that already exist and are fetched from upstream.
    /// </para>
    /// <para>
    /// <b>Declarative</b> is not a creditor at all. It is a MERCHANT — a shop — and its "bills" are
    /// the items it sells. The row is shaped like a biller because that is the table it was put in,
    /// not because it is one. A terminal browsing the declarative catalogue is browsing a store.
    /// </para>
    /// <para>
    /// Kept as strings rather than an enum for the same reason every other classifier on this entity
    /// is (<c>BusinessType</c>, <c>RiskLevel</c>, <c>KycStatus</c>): the column is read by the
    /// back office and by SQL, and an int would make those two places guess.
    /// </para>
    /// </summary>
    public static class BillerTypes
    {
        /// <summary>A creditor. Its bills are debts fetched from Fatourati.</summary>
        public const string Extractive = "EXTRACTIVE";

        /// <summary>A merchant/store. Its "bills" are the articles it sells.</summary>
        public const string Declarative = "DECLARATIVE";

        /// <summary>
        /// NULL — the state every row predating this column is in. Deliberately NOT treated as either
        /// kind: an unclassified row is still shown, so adding the column empties nobody's catalogue.
        /// Only a row explicitly marked as the OTHER kind is filtered out. Once the data is classified,
        /// "unclassified" is the empty set and the filter is exact.
        /// </summary>
        public const string? Unclassified = null;

        public static bool IsExplicitly(string? value, string kind)
            => !string.IsNullOrWhiteSpace(value)
               && string.Equals(value.Trim(), kind, System.StringComparison.OrdinalIgnoreCase);
    }
}
