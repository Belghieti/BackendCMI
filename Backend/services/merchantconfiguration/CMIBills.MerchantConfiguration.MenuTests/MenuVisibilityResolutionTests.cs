using System;
using System.Collections.Generic;
using CMIBills.MerchantConfiguration.Services.MenuResolution;
using Shouldly;
using Xunit;

namespace CMIBills.MerchantConfiguration.MenuTests
{
    /// <summary>
    /// Semantics of the per-line nearest-explicit-wins visibility resolution over Terminal → PDV →
    /// Operator. This is the pure core that the cached <c>ActorMenuLineVisibilityResolver</c> delegates to.
    /// </summary>
    public class MenuVisibilityResolutionTests
    {
        private static readonly Guid Terminal = Guid.Parse("11111111-1111-1111-1111-111111111111");
        private static readonly Guid Pdv = Guid.Parse("22222222-2222-2222-2222-222222222222");
        private static readonly Guid Operator = Guid.Parse("33333333-3333-3333-3333-333333333333");

        private static IReadOnlyList<Guid> FullChain() => new[] { Terminal, Pdv, Operator };

        private static IReadOnlyDictionary<Guid, IReadOnlyDictionary<int, bool>> Overrides(
            params (Guid actor, (int line, bool enabled)[] rows)[] actors)
        {
            var map = new Dictionary<Guid, IReadOnlyDictionary<int, bool>>();
            foreach (var (actor, rows) in actors)
            {
                var inner = new Dictionary<int, bool>();
                foreach (var (line, enabled) in rows)
                {
                    inner[line] = enabled;
                }
                map[actor] = inner;
            }
            return map;
        }

        [Fact]
        public void OptOut_default_no_rows_anywhere_line_is_visible()
        {
            var result = MenuVisibilityResolution.Resolve(
                FullChain(),
                Overrides(),
                new[] { 1, 2, 3 });

            result[1].ShouldBeTrue();
            result[2].ShouldBeTrue();
            result[3].ShouldBeTrue();
        }

        [Fact]
        public void Explicit_false_hides_the_line()
        {
            var result = MenuVisibilityResolution.Resolve(
                FullChain(),
                Overrides((Operator, new[] { (10, false) })),
                new[] { 10 });

            result[10].ShouldBeFalse();
        }

        [Fact]
        public void Operator_false_is_inherited_downward_when_no_nearer_row()
        {
            // Only the operator has a row; terminal & pdv inherit it.
            var result = MenuVisibilityResolution.Resolve(
                FullChain(),
                Overrides((Operator, new[] { (5, false) })),
                new[] { 5 });

            result[5].ShouldBeFalse();
        }

        [Fact]
        public void Terminal_override_beats_pdv()
        {
            // PDV hides line 7, terminal re-enables it -> terminal (nearest) wins.
            var result = MenuVisibilityResolution.Resolve(
                FullChain(),
                Overrides(
                    (Terminal, new[] { (7, true) }),
                    (Pdv, new[] { (7, false) })),
                new[] { 7 });

            result[7].ShouldBeTrue();
        }

        [Fact]
        public void Pdv_beats_operator()
        {
            // Operator hides line 8, PDV re-enables it -> PDV (nearer than operator) wins.
            var result = MenuVisibilityResolution.Resolve(
                FullChain(),
                Overrides(
                    (Pdv, new[] { (8, true) }),
                    (Operator, new[] { (8, false) })),
                new[] { 8 });

            result[8].ShouldBeTrue();
        }

        [Fact]
        public void Per_line_independence_one_terminal_override_does_not_affect_unrelated_lines()
        {
            // Terminal explicitly hides line 1 only. Lines 2 and 3 (with a PDV/operator row or none)
            // MUST be resolved independently and NOT suppressed by line 1's terminal row.
            var result = MenuVisibilityResolution.Resolve(
                FullChain(),
                Overrides(
                    (Terminal, new[] { (1, false) }),
                    (Pdv, new[] { (2, true) })),
                new[] { 1, 2, 3 });

            result[1].ShouldBeFalse(); // explicit terminal hide
            result[2].ShouldBeTrue();  // pdv explicit enable
            result[3].ShouldBeTrue();  // no row anywhere -> opt-out default visible
        }

        [Fact]
        public void Missing_nearer_level_falls_through_to_next_actor_in_chain()
        {
            // No terminal-level actor at all (e.g. terminal actor id null): chain starts at PDV.
            var result = MenuVisibilityResolution.Resolve(
                new[] { Pdv, Operator },
                Overrides((Operator, new[] { (9, false) })),
                new[] { 9 });

            result[9].ShouldBeFalse();
        }

        [Fact]
        public void Empty_chain_yields_opt_out_visible_for_all()
        {
            var result = MenuVisibilityResolution.Resolve(
                Array.Empty<Guid>(),
                Overrides((Operator, new[] { (1, false) })),
                new[] { 1, 2 });

            result[1].ShouldBeTrue();
            result[2].ShouldBeTrue();
        }
    }
}
