using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.POSAuthentication.Data;

namespace CMIBills.POSAuthentication.Terminals
{
    public class EfCoreTerminalRepository : EfCoreTerminalRepositoryBase, ITerminalRepository
    {
        public EfCoreTerminalRepository(IDbContextProvider<POSAuthenticationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public virtual async Task<List<Terminal>> GetListByPdvIdAsync(
            Guid pdvId,
            CancellationToken cancellationToken = default)
        {
            var query = await GetQueryableAsync();

            return await query
                .Where(e => e.PdvId == pdvId)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }

        /// <summary>
        /// MULTI-MERCHANT (S3.3). One entry per physical BOX on the generated list and count.
        ///
        /// <para>
        /// A multi-merchant box is one Host row plus one row per merchant, so a three-merchant box
        /// read flat is four terminals: <c>GetCountAsync</c> returns 4 and <c>GetListAsync</c> pages
        /// over 4 rows. <c>GetTerminalsWithActorsAsync</c> already folds them
        /// (<c>HostedTerminalGrouping</c>), but it does its own query; the Suite-generated pair goes
        /// through this method and nothing else, which makes this the one place where "a box is one
        /// entry" can be made true for BOTH of them at once and stay true for the count as well as
        /// the page.
        /// </para>
        ///
        /// <para>
        /// <b>Overridden here, not in the base.</b> <c>EfCoreTerminalRepositoryBase</c> is ABP-Suite
        /// generated; this derived class is the regen-safe half. <c>ApplyFilter</c> is the only member
        /// both <c>GetListAsync</c> and <c>GetCountAsync</c> share, so shaping it keeps the SQL paging
        /// and the SQL count intact — the alternative, folding rows in memory the way the with-actors
        /// path does, would mean materialising the whole fleet on every page of a plain CRUD list.
        /// </para>
        ///
        /// <para>
        /// <b>A hosted row whose host is not in the filtered set is PROMOTED, not dropped</b> — the
        /// same rule, and the same reason, as <c>HostedTerminalGrouping</c>: searching for one
        /// merchant and getting an empty page looks exactly like that terminal not existing. That is
        /// what the correlated <c>NOT EXISTS</c> below expresses: drop a hosted row only when the box
        /// it hangs under is itself in the answer, because only then is it already represented.
        /// </para>
        ///
        /// <para>
        /// For a fleet in which every row is Standalone — every row today — <c>ParentTerminalId</c> is
        /// null everywhere, the predicate is universally true and this is the identity function. That
        /// is what keeps the Epic 0 recorded per-PDV counts exactly where they were.
        /// </para>
        /// </summary>
        protected override IQueryable<Terminal> ApplyFilter(
            IQueryable<Terminal> query,
            string? filterText = null,
            Guid? actorId = null,
            Guid? pdvId = null,
            Guid? terminalBrandId = null,
            Guid? terminalModelId = null,
            Guid? terminalOsId = null,
            Guid? terminalTypeId = null,
            Guid? terminalCapacityId = null,
            Guid? terminalStatusId = null,
            string? serialNumber = null,
            string? macAddress = null,
            string? ipAddress = null,
            DateTime? installationDateMin = null,
            DateTime? installationDateMax = null,
            DateTime? lastActivityMin = null,
            DateTime? lastActivityMax = null,
            int? batteryLevelMin = null,
            int? batteryLevelMax = null,
            int? signalStrengthMin = null,
            int? signalStrengthMax = null,
            double? temperatureMin = null,
            double? temperatureMax = null,
            long? uptimeMin = null,
            long? uptimeMax = null,
            DateTime? lastRebootTimeMin = null,
            DateTime? lastRebootTimeMax = null,
            string? configurationHash = null,
            string? imprint = null,
            string? publicKey = null,
            Guid? parentActorId = null)
        {
            var filtered = base.ApplyFilter(
                query, filterText, actorId, pdvId, terminalBrandId, terminalModelId, terminalOsId,
                terminalTypeId, terminalCapacityId, terminalStatusId, serialNumber, macAddress,
                ipAddress, installationDateMin, installationDateMax, lastActivityMin, lastActivityMax,
                batteryLevelMin, batteryLevelMax, signalStrengthMin, signalStrengthMax, temperatureMin,
                temperatureMax, uptimeMin, uptimeMax, lastRebootTimeMin, lastRebootTimeMax,
                configurationHash, imprint, publicKey, parentActorId);

            return OneRowPerBox(filtered);
        }

        /// <summary>
        /// Keeps every row that is not hosted, plus every hosted row whose host is absent from
        /// <paramref name="filtered"/>. Split out from <see cref="ApplyFilter"/> so the rule can be
        /// stated - and tested - without restating thirty filter arguments to reach it.
        ///
        /// <para>
        /// <c>!Any(...)</c> rather than <c>!Select(..).Contains(..)</c>: EF Core renders it as
        /// <c>NOT EXISTS</c>, which needs no reasoning about NULLs inside an <c>IN</c> list and is the
        /// form both PostgreSQL and Oracle plan well. The <c>HasValue</c> test short-circuits, so the
        /// subquery is only reached for a row that really has a host.
        /// </para>
        /// </summary>
        public static IQueryable<Terminal> OneRowPerBox(IQueryable<Terminal> filtered)
        {
            if (filtered == null)
            {
                throw new ArgumentNullException(nameof(filtered));
            }

            return filtered.Where(t =>
                !t.ParentTerminalId.HasValue ||
                !filtered.Any(host => host.Id == t.ParentTerminalId.Value));
        }
    }
}
