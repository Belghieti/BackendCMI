using System;
using System.Linq;
using System.Linq.Expressions;

namespace CMIBills.MerchantConfiguration.Entities.Views
{
    /// <summary>
    /// MULTI-MERCHANT (S3.3 / ADR-004). The filter every <b>list-type</b> read over
    /// <c>vw_terminal_configuration2</c> has to apply, and the reason it exists.
    ///
    /// <para>
    /// A Host — the physical box several merchants share — has a NULL <c>PdvId</c>, which is how it
    /// says it bills for nobody. The view joins the merchant chain with <c>LEFT JOIN</c>, so a host
    /// does not disappear from it: it appears as a row with a null merchant, a null PDV and a null
    /// acquirer. Fetched <b>by id</b> that is exactly right — it is the device block Epic 5 composes a
    /// host configuration from, and <c>ITerminalConfigurationRepository.GetByTerminalIdAsync</c>
    /// deliberately does not filter. Fetched as a <b>list</b> it is wrong twice over: the box is not a
    /// merchant terminal, and everything downstream that reads <c>MerchantActorId</c> would see a null
    /// where it expects an acquirer.
    /// </para>
    ///
    /// <para>
    /// There is no list-type read over the view today — this is a filter for the read someone will
    /// write. It is here, named and tested, so that the first person to need one finds the answer
    /// instead of inventing <c>Where(v =&gt; v.PdvId != null)</c> and getting the column right by luck.
    /// </para>
    /// </summary>
    public static class TerminalConfigurationViewFilters
    {
        /// <summary>
        /// Keeps the rows that belong to a merchant — Standalone and Hosted terminals — and drops
        /// Host rows.
        ///
        /// <para>
        /// It tests <c>MerchantActorId</c>, not <c>PdvId</c>: <c>PdvId</c> is projected as text and a
        /// broken merchant chain can null it for reasons unrelated to hosting, while
        /// <c>MerchantActorId</c> is the acquirer anchor every downstream reader actually needs. A row
        /// without one cannot be resolved to an acquirer whatever its role, so excluding it is right
        /// either way.
        /// </para>
        /// </summary>
        public static readonly Expression<Func<TerminalConfigurationView, bool>> MerchantRowsOnly =
            view => view.MerchantActorId != null;

        /// <summary>
        /// Applies <see cref="MerchantRowsOnly"/>. Use this on every list-type read of the view;
        /// by-id reads must NOT use it — see the class remarks.
        /// </summary>
        public static IQueryable<TerminalConfigurationView> ExcludingHostRows(
            this IQueryable<TerminalConfigurationView> query)
        {
            if (query == null)
            {
                throw new ArgumentNullException(nameof(query));
            }

            return query.Where(MerchantRowsOnly);
        }
    }
}
