using System;

namespace CMIBills.MerchantConfiguration.Security
{
    /// <summary>
    /// F-22: neutralises Dynamic-LINQ (System.Linq.Dynamic.Core) sort injection. The ABP "Sorting"
    /// string is parsed as an EXPRESSION by <c>OrderBy(string)</c>, so an attacker can pass a
    /// conditional (e.g. <c>iif(Secret.StartsWith("a"),0,1)</c>) to turn result order into an oracle
    /// that leaks a non-returned column one bit at a time (or a costly expression → DoS).
    ///
    /// This validates that the string is a plain ABP sort — a comma-list of "<c>Field [asc|desc]</c>"
    /// where Field is a dotted identifier path. Anything containing parentheses, operators, method
    /// calls, quotes or extra tokens is rejected, so only legitimate column sorts reach OrderBy.
    /// A rejected value falls back to the caller's default sort (via <see cref="Sanitize"/>) or the
    /// caller's existing safe branch (via <see cref="IsSafe"/>) — so no legitimate request regresses,
    /// and an unknown column still throws downstream exactly as it did before.
    /// </summary>
    public static class SortingSanitizer
    {
        /// <summary>Returns <paramref name="sorting"/> when it is a safe plain sort, otherwise <paramref name="fallback"/>.</summary>
        public static string Sanitize(string? sorting, string fallback)
            => IsSafe(sorting) ? sorting! : fallback;

        /// <summary>True only for a comma-list of "<c>Field [asc|desc]</c>" with Field a dotted identifier path.</summary>
        public static bool IsSafe(string? sorting)
        {
            if (string.IsNullOrWhiteSpace(sorting))
            {
                return false;
            }

            foreach (var rawClause in sorting.Split(','))
            {
                var clause = rawClause.Trim();
                if (clause.Length == 0)
                {
                    return false;
                }

                var parts = clause.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 1 || parts.Length > 2)
                {
                    return false;
                }

                if (!IsIdentifierPath(parts[0]))
                {
                    return false;
                }

                if (parts.Length == 2
                    && !parts[1].Equals("asc", StringComparison.OrdinalIgnoreCase)
                    && !parts[1].Equals("desc", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        // A dotted path of plain identifiers ("Name", "Actor.Name"). No parens, operators, quotes,
        // whitespace or method calls — which is everything Dynamic-LINQ needs to build an oracle.
        private static bool IsIdentifierPath(string field)
        {
            foreach (var segment in field.Split('.'))
            {
                if (segment.Length == 0 || (!char.IsLetter(segment[0]) && segment[0] != '_'))
                {
                    return false;
                }

                for (var i = 1; i < segment.Length; i++)
                {
                    var c = segment[i];
                    if (!char.IsLetterOrDigit(c) && c != '_')
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
