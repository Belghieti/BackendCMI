using System;
using System.Collections.Generic;
using System.Linq;
using CMIBills.MerchantConfiguration.MenuLines;
using CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations;

namespace CMIBills.MerchantConfiguration.Services.MenuResolution
{
    /// <summary>
    /// Pure composition of the effective TPE/SoftPOS menu from the raw MenuLine catalog, the resolved
    /// per-actor visibility map and the terminal's per-mode enablement flags.
    ///
    /// Filter order (see task spec):
    ///   1. IsActive == true              (inactive rows dropped server-side; not emitted as Show=false)
    ///   2. drop invalid/junk rows        (e.g. the literal "string" Swagger placeholder row)
    ///   3. per-actor visibility          (from <see cref="MenuVisibilityResolution"/>; default = visible)
    ///   4. mode-AND                      (a line with a non-null PaymentModeCode is kept only if the
    ///                                      matching mode flag is true; NULL code => no gate; unknown
    ///                                      code => hidden, fail-safe — never show a button that 401s)
    ///   5. group/child collapse          (RECURSIVE to arbitrary depth — a group survives only if it has
    ///                                      >= 1 surviving leaf descendant; orphans whose parent chain is
    ///                                      missing/inactive/hidden/not-a-group are dropped; Order is kept
    ///                                      within each parent; cycles / self-parents are guarded).
    ///
    /// No infrastructure dependencies, so it is unit-testable directly.
    /// </summary>
    public static class TpeMenuComposer
    {
        // Defensive cap so a pathological/cyclic ParentId graph can never spin forever.
        private const int MaxDepth = 128;

        public static List<MenuItemDto> Compose(
            IReadOnlyCollection<MenuLineDto> menuLines,
            IReadOnlyDictionary<int, bool> visibility,
            bool extractiveActive,
            bool declarativeActive,
            bool pushActive)
        {
            if (menuLines == null || menuLines.Count == 0)
            {
                return new List<MenuItemDto>();
            }

            // Steps 1-4: reduce to the set of candidate lines that pass active + junk + visibility + mode.
            var candidates = new List<MenuLineDto>();
            foreach (var line in menuLines)
            {
                if (line == null)
                {
                    continue;
                }

                if (!line.IsActive)
                {
                    continue; // (1)
                }

                if (IsJunk(line))
                {
                    continue; // (2)
                }

                if (!IsVisible(visibility, line.Id))
                {
                    continue; // (3)
                }

                if (!PassesModeGate(line.PaymentModeCode, extractiveActive, declarativeActive, pushActive))
                {
                    continue; // (4)
                }

                candidates.Add(line);
            }

            // Step 5: recursive group/child collapse.
            var candidateById = new Dictionary<int, MenuLineDto>();
            foreach (var c in candidates)
            {
                // If two candidates share an id (shouldn't happen), the first wins deterministically.
                candidateById.TryAdd(c.Id, c);
            }

            var childrenByParent = candidates
                .Where(c => c.ParentId.HasValue)
                .GroupBy(c => c.ParentId!.Value)
                .ToDictionary(g => g.Key, g => g.OrderBy(c => c.Order).ThenBy(c => c.Id).ToList());

            var topLevel = candidates
                .Where(c => c.ParentId == null)
                .OrderBy(c => c.Order)
                .ThenBy(c => c.Id)
                .ToList();

            var survivesMemo = new Dictionary<int, bool>();
            var output = new List<MenuItemDto>();

            foreach (var node in topLevel)
            {
                EmitIfSurvives(node, candidateById, childrenByParent, survivesMemo, output, depth: 0);
            }

            return output;
        }

        /// <summary>
        /// Emit <paramref name="node"/> (and, for a group, its surviving subtree in order) into
        /// <paramref name="output"/> iff it survives. Callers pass only attached nodes (top-level, or a
        /// child reached through a surviving group), so attachment is guaranteed by construction.
        /// </summary>
        private static void EmitIfSurvives(
            MenuLineDto node,
            IReadOnlyDictionary<int, MenuLineDto> candidateById,
            IReadOnlyDictionary<int, List<MenuLineDto>> childrenByParent,
            Dictionary<int, bool> survivesMemo,
            List<MenuItemDto> output,
            int depth)
        {
            if (depth > MaxDepth)
            {
                return; // cycle / runaway guard
            }

            if (!Survives(node, candidateById, childrenByParent, survivesMemo, depth))
            {
                return;
            }

            output.Add(ToDto(node));

            if (!node.IsGroup)
            {
                return;
            }

            if (childrenByParent.TryGetValue(node.Id, out var children))
            {
                foreach (var child in children)
                {
                    EmitIfSurvives(child, candidateById, childrenByParent, survivesMemo, output, depth + 1);
                }
            }
        }

        /// <summary>
        /// A leaf survives (it is attached — the caller only descends through surviving groups). A group
        /// survives iff it has at least one surviving leaf descendant (recursive empty-group collapse).
        /// </summary>
        private static bool Survives(
            MenuLineDto node,
            IReadOnlyDictionary<int, MenuLineDto> candidateById,
            IReadOnlyDictionary<int, List<MenuLineDto>> childrenByParent,
            Dictionary<int, bool> survivesMemo,
            int depth)
        {
            if (!node.IsGroup)
            {
                return true;
            }

            if (survivesMemo.TryGetValue(node.Id, out var cached))
            {
                return cached;
            }

            // Guard against a cycle re-entering this group while it is being evaluated.
            survivesMemo[node.Id] = false;

            var hasSurvivingLeaf = false;
            if (depth <= MaxDepth && childrenByParent.TryGetValue(node.Id, out var children))
            {
                foreach (var child in children)
                {
                    if (Survives(child, candidateById, childrenByParent, survivesMemo, depth + 1))
                    {
                        hasSurvivingLeaf = true;
                        break;
                    }
                }
            }

            survivesMemo[node.Id] = hasSurvivingLeaf;
            return hasSurvivingLeaf;
        }

        private static bool IsVisible(IReadOnlyDictionary<int, bool> visibility, int lineId)
        {
            // Opt-out default: visible unless explicitly resolved to false.
            return visibility == null || !visibility.TryGetValue(lineId, out var v) || v;
        }

        private static bool PassesModeGate(
            string? paymentModeCode,
            bool extractiveActive,
            bool declarativeActive,
            bool pushActive)
        {
            if (string.IsNullOrWhiteSpace(paymentModeCode))
            {
                return true; // NULL code => not mode-gated.
            }

            return paymentModeCode switch
            {
                MenuLinePaymentModeCodes.Extractive => extractiveActive,
                MenuLinePaymentModeCodes.Declarative => declarativeActive,
                MenuLinePaymentModeCodes.TpePush => pushActive,
                // Unknown / unmapped code => hide (fail-safe: never surface a button the endpoint 401s).
                _ => false
            };
        }

        /// <summary>
        /// Heuristic junk filter: reject rows that were never really configured (empty Code/DisplayName)
        /// or that carry the literal "string" Swagger placeholder value in Code / Route / DisplayName.
        /// </summary>
        private static bool IsJunk(MenuLineDto line)
        {
            if (string.IsNullOrWhiteSpace(line.Code) || string.IsNullOrWhiteSpace(line.DisplayName))
            {
                return true;
            }

            if (IsPlaceholder(line.Code) || IsPlaceholder(line.DisplayName) || IsPlaceholder(line.Route))
            {
                return true;
            }

            return false;
        }

        private static bool IsPlaceholder(string? value)
        {
            return value != null && string.Equals(value.Trim(), "string", StringComparison.OrdinalIgnoreCase);
        }

        private static MenuItemDto ToDto(MenuLineDto line)
        {
            return new MenuItemDto
            {
                Id = line.Id,
                Show = true,
                Label = line.DisplayName,
                Icon = line.Icon,
                Route = line.Route,
                Order = line.Order,
                IsGroup = line.IsGroup,
                ParentId = line.ParentId
            };
        }
    }
}
