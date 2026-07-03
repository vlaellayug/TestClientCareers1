namespace Ph.Ats.WorkdayDirect.EasyApply
{
    /// <summary>
    /// Compares Workday questionnaire <c>Q_Order</c> values.
    /// </summary>
    /// <remarks>
    /// Workday supplies question order as an outline-style alphabetic token rather than a number,
    /// for example <c>a</c>, <c>b</c>, <c>b.a</c>, <c>c</c> ... <c>z</c>, <c>aa</c>. Dotted segments
    /// denote nesting: a child question (<c>b.a</c>) sorts after its parent (<c>b</c>) but before the
    /// next top-level question (<c>c</c>). Within a segment the ordering is spreadsheet-column style —
    /// shorter tokens first, then ordinal — so <c>z</c> sorts before <c>aa</c>. Values that are missing
    /// or malformed sort last so a bad value never silently jumps to the top of the list.
    /// </remarks>
    public sealed class WorkdayQuestionOrderComparer : IComparer<string?>
    {
        public static WorkdayQuestionOrderComparer Instance { get; } = new();

        public int Compare(string? x, string? y)
        {
            var xEmpty = string.IsNullOrWhiteSpace(x);
            var yEmpty = string.IsNullOrWhiteSpace(y);

            // Missing/malformed values sort last.
            if (xEmpty || yEmpty)
            {
                return xEmpty == yEmpty ? 0 : (xEmpty ? 1 : -1);
            }

            var xSegments = x!.Split('.');
            var ySegments = y!.Split('.');

            var shared = Math.Min(xSegments.Length, ySegments.Length);
            for (var i = 0; i < shared; i++)
            {
                var segmentComparison = CompareSegment(xSegments[i], ySegments[i]);
                if (segmentComparison != 0)
                {
                    return segmentComparison;
                }
            }

            // All shared segments equal: the shorter prefix (the parent) sorts first.
            return xSegments.Length.CompareTo(ySegments.Length);
        }

        /// <summary>
        /// Compares a single order segment spreadsheet-column style: shorter tokens sort first
        /// (so <c>z</c> precedes <c>aa</c>), then a case-insensitive ordinal comparison breaks ties
        /// between equal-length tokens.
        /// </summary>
        private static int CompareSegment(string x, string y)
        {
            if (x.Length != y.Length)
            {
                return x.Length.CompareTo(y.Length);
            }

            return string.Compare(x, y, StringComparison.OrdinalIgnoreCase);
        }
    }
}
