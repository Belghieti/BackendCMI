using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Dynamic.Core;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using CMIBills.MerchantConfiguration.Data;

namespace CMIBills.MerchantConfiguration.BillGroups
{
    public class EfCoreBillGroupRepository : EfCoreBillGroupRepositoryBase, IBillGroupRepository
    {
        public EfCoreBillGroupRepository(IDbContextProvider<MerchantConfigurationDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }


        /// <summary>
        /// Finds existing group by checking if there's a group that contains exactly the same bills
        /// This method ensures EXACT combination - same count, same bills, no more, no less
        /// </summary>
        /// <param name="billIds">List of bill IDs to search for</param>
        /// <returns>List of bill groups that contain exactly these bills</returns>
        //public virtual async Task<List<BillGroup>> FindGroupByBillsAsync(List<Guid> billIds)
        //{
        //    if (billIds == null || !billIds.Any())
        //        return new List<BillGroup>();

        //    var dbSet = await GetDbSetAsync();
        //    var requestedBillCount = billIds.Count;
        //    var sortedRequestedBills = billIds.OrderBy(x => x).ToList();

        //    // Step 1: Find all groups that have exactly the same number of bills
        //    var groupsWithSameBillCount = await dbSet
        //        .GroupBy(bg => bg.Code)
        //        .Where(g => g.Count() == requestedBillCount)
        //        .Select(g => new {
        //            GroupCode = g.Key,
        //            BillIds = g.Select(x => x.BillId).OrderBy(x => x).ToList()
        //        })
        //        .ToListAsync();

        //    // Step 2: Find the group that has exactly the same bills
        //    foreach (var group in groupsWithSameBillCount)
        //    {
        //        // Compare sorted lists to ensure exact match
        //        if (sortedRequestedBills.SequenceEqual(group.BillIds))
        //        {
        //            // Found exact match, return all bill groups with this code
        //            return await dbSet
        //                .Where(bg => bg.Code == group.GroupCode)
        //                .OrderBy(bg => bg.Id)
        //                .ToListAsync();
        //        }
        //    }

        //    return new List<BillGroup>();
        //}



        public virtual async Task<List<BillGroup>> FindGroupByBillsAsync(List<Guid> billIds)
        {
            if (billIds == null || !billIds.Any())
                return new List<BillGroup>();

            var dbSet = await GetDbSetAsync();
            var requestedBillCount = billIds.Count;

            // OPTIMIZED: Pure SQL approach - everything happens in the database
            // Find groups where:
            // 1. Group has exactly requestedBillCount bills
            // 2. ALL bills in the group are in our billIds list
            // This ensures exact match without pulling data into memory

            // OPTIMIZED for Oracle compatibility: Two-step approach with HashSet comparison
            // Step 1: Database query - get groups with matching count (Oracle-compatible)
            var candidateGroups = await dbSet
                .GroupBy(bg => bg.Code)
                .Where(g => g.Count() == requestedBillCount)
                .Select(g => new
                {
                    GroupCode = g.Key,
                    BillIds = g.Select(bg => bg.BillId).ToList()
                })
                .ToListAsync();

            // Step 2: Client-side matching using HashSet for O(1) performance
            // Avoids Oracle translation issues with .All() and nested .Contains()
            var requestedBillSet = new HashSet<Guid>(billIds);
            string? matchingGroupCode = null;

            foreach (var group in candidateGroups)
            {
                var groupBillSet = new HashSet<Guid>(group.BillIds);

                // Exact match: same count (already filtered) AND same bills
                if (groupBillSet.SetEquals(requestedBillSet))
                {
                    matchingGroupCode = group.GroupCode;
                    break;
                }
            }

            if (matchingGroupCode == null)
                return new List<BillGroup>();

            // Return all bill groups with the matching code
            return await dbSet
                .Where(bg => bg.Code == matchingGroupCode)
                .OrderBy(bg => bg.Id)
                .ToListAsync();
        }

        /// <summary>
        /// Checks if there exists a group with exactly the same combination of bills
        /// </summary>
        /// <param name="billIds">List of bill IDs to check</param>
        /// <returns>True if exact combination exists, false otherwise</returns>
        public virtual async Task<bool> GroupExistsByBillsAsync(List<Guid> billIds)
        {
            var existingGroups = await FindGroupByBillsAsync(billIds);
            return existingGroups.Any();
        }

        /// <summary>
        /// Finds all bill groups with the specified group code
        /// </summary>
        /// <param name="groupCode">The group code to search for</param>
        /// <returns>List of bill groups with the same group code</returns>
        /// <summary>
        /// Is this bill in this bill group?
        ///
        /// <para>
        /// Matches on the bill CODE or the bill ID, and that is deliberately a superset of what the
        /// catalogue read does. <see cref="FindByGroupCodeAsync"/> collects <c>BillId</c> values and
        /// joins them to <c>Bills.Id</c>, and that join is known to miss when a <c>BillGroups.BillId</c>
        /// was written with the wrong GUID byte order - the bill silently drops out of the catalogue.
        /// </para>
        ///
        /// <para>
        /// Inheriting that here would mean REFUSING a payment for a bill that is genuinely in the
        /// group, which is a far worse failure than showing one bill too few. A refusal check should
        /// err towards permitting: never refuse something the operator can legitimately see. So a
        /// match on either column counts, and the two disagreeing is a data fault to fix in the
        /// group, not a reason to reject money.
        /// </para>
        ///
        /// <para>
        /// Soft-deleted and inactive rows never count: an entitlement that was withdrawn is withdrawn.
        /// </para>
        /// </summary>
        public virtual async Task<bool> IsBillInGroupAsync(string groupCode, string billCode, Guid? billId = null)
        {
            if (string.IsNullOrWhiteSpace(groupCode))
            {
                return false;
            }

            var dbSet = await GetDbSetAsync();

            return await dbSet.AnyAsync(bg =>
                bg.Code == groupCode
                && bg.IsActive
                && ((billCode != null && bg.BillCode == billCode)
                    || (billId.HasValue && bg.BillId == billId.Value)));
        }

        public virtual async Task<List<BillGroup>> FindByGroupCodeAsync(string groupCode)
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .Where(bg => bg.Code == groupCode)
                .OrderBy(bg => bg.Id)
                .ToListAsync();
        }

        /// <summary>
        /// Checks if any bill group exists with the specified group code
        /// </summary>
        /// <param name="groupCode">The group code to check</param>
        /// <returns>True if group exists, false otherwise</returns>
        public virtual async Task<bool> GroupExistsAsync(string groupCode)
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet.AnyAsync(bg => bg.Code == groupCode);
        }

        

        /// <summary>
        /// Gets distinct group codes
        /// </summary>
        /// <returns>List of unique group codes</returns>
        public virtual async Task<List<string>> GetDistinctGroupCodesAsync()
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .Select(bg => bg.Code)
                .Distinct()
                .OrderBy(code => code)
                .ToListAsync();
        }

        /// <summary>
        /// Gets all bills in a specific group
        /// </summary>
        /// <param name="groupCode">The group code</param>
        /// <returns>List of bill IDs in the group</returns>
        public virtual async Task<List<Guid>> GetBillIdsByGroupCodeAsync(string groupCode)
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .Where(bg => bg.Code == groupCode)
                .Select(bg => bg.BillId)
                .OrderBy(billId => billId)
                .ToListAsync();
        }

        /// <summary>
        /// Deletes all bill groups with the specified group code
        /// </summary>
        /// <param name="groupCode">The group code to delete</param>
        public virtual async Task DeleteByGroupCodeAsync(string groupCode)
        {
            var dbSet = await GetDbSetAsync();
            var billGroupsToDelete = await dbSet
                .Where(bg => bg.Code == groupCode)
                .ToListAsync();

            foreach (var billGroup in billGroupsToDelete)
            {
                dbSet.Remove(billGroup);
            }
        }

        /// <summary>
        /// Gets groups with their bill counts for reporting/statistics
        /// </summary>
        /// <returns>Dictionary where key is group code and value is bill count</returns>
        public virtual async Task<Dictionary<string, int>> GetGroupBillCountsAsync()
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .GroupBy(bg => bg.Code)
                .ToDictionaryAsync(g => g.Key, g => g.Count());
        }
    }
}