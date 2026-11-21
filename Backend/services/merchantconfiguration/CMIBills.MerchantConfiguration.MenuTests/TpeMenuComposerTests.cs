using System.Collections.Generic;
using System.Linq;
using CMIBills.MerchantConfiguration.MenuLines;
using CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations;
using CMIBills.MerchantConfiguration.Services.MenuResolution;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    /// <summary>
    /// Composition of the effective menu: active filter, junk filter, per-actor visibility, mode-AND
    /// gate, and group/child collapse — plus ordering.
    /// </summary>
    public class TpeMenuComposerTests
    {
        private static MenuLineDto Line(
            int id,
            string code,
            bool isActive = true,
            bool isGroup = false,
            int? parentId = null,
            int order = 0,
            string? paymentModeCode = null,
            string? route = null,
            string? displayName = null)
        {
            return new MenuLineDto
            {
                Id = id,
                Name = code,
                Code = code,
                DisplayName = displayName ?? code,
                Route = route ?? "/" + code.ToLowerInvariant(),
                Order = order,
                IsActive = isActive,
                IsGroup = isGroup,
                ParentId = parentId,
                PaymentModeCode = paymentModeCode,
                ConcurrencyStamp = "x"
            };
        }

        private static Dictionary<int, bool> NoVisibilityOverrides() => new();

        private static List<int> Ids(List<MenuItemDto> items) => items.Select(i => i.Id).ToList();

        [Fact]
        public void Inactive_rows_are_dropped_not_emitted_with_show_false()
        {
            var lines = new List<MenuLineDto>
            {
                Line(1, "ACTIVE", isActive: true),
                Line(2, "INACTIVE", isActive: false)
            };

            var result = TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), true, true, true);

            Ids(result).ShouldBe(new[] { 1 });
            result.All(i => i.Show).ShouldBeTrue();
        }

        [Fact]
        public void Junk_placeholder_string_row_is_dropped()
        {
            var lines = new List<MenuLineDto>
            {
                Line(1, "REAL"),
                Line(2, "string"),                       // Swagger placeholder Code
                Line(3, "OK2", route: "string"),         // Swagger placeholder Route
                Line(4, "OK3", displayName: "string")    // Swagger placeholder DisplayName
            };

            var result = TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), true, true, true);

            Ids(result).ShouldBe(new[] { 1 });
        }

        [Fact]
        public void Visibility_false_from_resolver_drops_the_line()
        {
            var lines = new List<MenuLineDto> { Line(1, "A"), Line(2, "B") };
            var visibility = new Dictionary<int, bool> { [2] = false };

            var result = TpeMenuComposer.Compose(lines, visibility, true, true, true);

            Ids(result).ShouldBe(new[] { 1 });
        }

        [Fact]
        public void ModeAnd_hides_mode_line_when_flag_false_shows_when_true()
        {
            var lines = new List<MenuLineDto>
            {
                Line(1, "EXT", paymentModeCode: MenuLinePaymentModeCodes.Extractive)
            };

            TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), extractiveActive: false, declarativeActive: true, pushActive: true)
                .ShouldBeEmpty();

            Ids(TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), extractiveActive: true, declarativeActive: false, pushActive: false))
                .ShouldBe(new[] { 1 });
        }

        [Fact]
        public void ModeAnd_null_code_line_is_unaffected_by_mode_flags()
        {
            var lines = new List<MenuLineDto> { Line(1, "ACTION", paymentModeCode: null) };

            // All mode flags false -> a NULL-code action line still shows.
            Ids(TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), false, false, false))
                .ShouldBe(new[] { 1 });
        }

        [Fact]
        public void ModeAnd_unknown_code_is_hidden_failsafe()
        {
            var lines = new List<MenuLineDto> { Line(1, "WEIRD", paymentModeCode: "NOT_A_MODE") };

            TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), true, true, true)
                .ShouldBeEmpty();
        }

        [Fact]
        public void Each_mode_code_maps_to_its_own_flag()
        {
            var lines = new List<MenuLineDto>
            {
                Line(1, "PUSH", paymentModeCode: MenuLinePaymentModeCodes.TpePush),
                Line(2, "EXT", paymentModeCode: MenuLinePaymentModeCodes.Extractive),
                Line(3, "DEC", paymentModeCode: MenuLinePaymentModeCodes.Declarative)
            };

            // Only push active.
            Ids(TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), extractiveActive: false, declarativeActive: false, pushActive: true))
                .ShouldBe(new[] { 1 });
        }

        [Fact]
        public void Empty_group_is_removed_and_orphan_child_dropped()
        {
            var lines = new List<MenuLineDto>
            {
                Line(100, "GROUP_OK", isGroup: true, order: 1),
                Line(101, "CHILD_OK", parentId: 100, order: 1),

                // group whose only child is mode-gated out -> group must be removed
                Line(110, "GROUP_EMPTY", isGroup: true, order: 2),
                Line(111, "CHILD_GATED", parentId: 110, order: 1, paymentModeCode: MenuLinePaymentModeCodes.Extractive),

                // child pointing at a non-existent group -> orphan, dropped
                Line(121, "ORPHAN", parentId: 999, order: 1)
            };

            // extractive OFF so 111 is gated out => group 110 empty.
            var result = TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), extractiveActive: false, declarativeActive: true, pushActive: true);

            Ids(result).ShouldBe(new[] { 100, 101 });
        }

        [Fact]
        public void Group_and_children_ordering_top_level_by_order_children_after_parent()
        {
            var lines = new List<MenuLineDto>
            {
                Line(200, "LEAF_TOP", order: 0),
                Line(100, "GROUP", isGroup: true, order: 1),
                Line(101, "CHILD_A", parentId: 100, order: 2),
                Line(102, "CHILD_B", parentId: 100, order: 1)
            };

            var result = TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), true, true, true);

            // Top-level by order: LEAF_TOP(0), GROUP(1). GROUP's children by order: B(1), A(2).
            Ids(result).ShouldBe(new[] { 200, 100, 102, 101 });
            result.Single(i => i.Id == 100).IsGroup.ShouldBeTrue();
            result.Single(i => i.Id == 101).ParentId.ShouldBe(100);
        }

        [Fact]
        public void Child_survives_only_if_parent_group_survives()
        {
            // Group is hidden by the resolver -> its children must be dropped too.
            var lines = new List<MenuLineDto>
            {
                Line(100, "GROUP", isGroup: true, order: 1),
                Line(101, "CHILD", parentId: 100, order: 1)
            };
            var visibility = new Dictionary<int, bool> { [100] = false };

            TpeMenuComposer.Compose(lines, visibility, true, true, true)
                .ShouldBeEmpty();
        }

        [Fact]
        public void Nested_group_subgroup_leaf_survives_when_leaf_visible()
        {
            // group(100) -> subgroup(110) -> leaf(120). Recursive collapse must keep all three.
            var lines = new List<MenuLineDto>
            {
                Line(100, "GROUP", isGroup: true, order: 1),
                Line(110, "SUBGROUP", isGroup: true, parentId: 100, order: 1),
                Line(120, "LEAF", parentId: 110, order: 1)
            };

            var result = TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), true, true, true);

            Ids(result).ShouldBe(new[] { 100, 110, 120 });
            result.Single(i => i.Id == 110).IsGroup.ShouldBeTrue();
            result.Single(i => i.Id == 120).ParentId.ShouldBe(110);
        }

        [Fact]
        public void Nested_group_collapses_recursively_when_only_leaf_is_hidden()
        {
            // Same 2-level tree, but the only leaf is mode-gated out -> subgroup collapses -> group collapses.
            var lines = new List<MenuLineDto>
            {
                Line(100, "GROUP", isGroup: true, order: 1),
                Line(110, "SUBGROUP", isGroup: true, parentId: 100, order: 1),
                Line(120, "LEAF", parentId: 110, order: 1, paymentModeCode: MenuLinePaymentModeCodes.Extractive)
            };

            // extractive OFF -> leaf 120 gated out -> subgroup 110 empty -> group 100 empty -> all gone.
            var result = TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), extractiveActive: false, declarativeActive: true, pushActive: true);

            result.ShouldBeEmpty();
        }

        [Fact]
        public void Nested_group_keeps_group_when_a_sibling_subtree_survives()
        {
            // group(100) has subgroup(110)->leaf(120 hidden) AND a direct visible leaf(130).
            // 110 collapses, but 100 survives via 130, ordered by Order within the parent.
            var lines = new List<MenuLineDto>
            {
                Line(100, "GROUP", isGroup: true, order: 1),
                Line(110, "SUBGROUP", isGroup: true, parentId: 100, order: 1),
                Line(120, "HIDDEN_LEAF", parentId: 110, order: 1, paymentModeCode: MenuLinePaymentModeCodes.Extractive),
                Line(130, "VISIBLE_LEAF", parentId: 100, order: 2)
            };

            var result = TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), extractiveActive: false, declarativeActive: true, pushActive: true);

            Ids(result).ShouldBe(new[] { 100, 130 });
        }

        [Fact]
        public void Self_parent_and_cycle_do_not_hang_or_leak()
        {
            // Pathological ParentId graph: a self-parented group and a 2-node cycle. None are top-level,
            // so none are reachable from the root; the composer must terminate and drop them.
            var lines = new List<MenuLineDto>
            {
                Line(200, "SELF", isGroup: true, parentId: 200, order: 1),
                Line(300, "CYCLE_A", isGroup: true, parentId: 400, order: 1),
                Line(400, "CYCLE_B", isGroup: true, parentId: 300, order: 1),
                Line(500, "REAL_TOP", order: 2)
            };

            var result = TpeMenuComposer.Compose(lines, NoVisibilityOverrides(), true, true, true);

            Ids(result).ShouldBe(new[] { 500 });
        }

        [Fact]
        public void Case_12000002_extractive_and_declarative_enabled_both_mode_lines_pass_actions_always_pass()
        {
            // Terminal 12000002-style: EXTRACTIVE + DECLARATIVE enabled, PUSH disabled.
            var lines = new List<MenuLineDto>
            {
                Line(1, "PAY_EXTRACTIVE", paymentModeCode: MenuLinePaymentModeCodes.Extractive, order: 1),
                Line(2, "PAY_DECLARATIVE", paymentModeCode: MenuLinePaymentModeCodes.Declarative, order: 2),
                Line(3, "PAY_PUSH", paymentModeCode: MenuLinePaymentModeCodes.TpePush, order: 3),
                Line(4, "HISTORY", paymentModeCode: null, order: 4),   // action line, no mode gate
                Line(5, "SETTINGS", paymentModeCode: null, order: 5)   // action line, no mode gate
            };

            var result = TpeMenuComposer.Compose(
                lines,
                NoVisibilityOverrides(),
                extractiveActive: true,
                declarativeActive: true,
                pushActive: false);

            // Both enabled mode lines pass; the disabled PUSH mode line is hidden; action lines always pass.
            Ids(result).ShouldBe(new[] { 1, 2, 4, 5 });
        }
    }
}
