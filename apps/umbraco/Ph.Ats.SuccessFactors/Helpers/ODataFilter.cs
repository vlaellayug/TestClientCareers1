namespace Ph.Ats.SuccessFactors.Helpers
{
    internal static class ODataFilter
    {
        // Very small “escape” helper for OData string literals: ' => ''
        public static string Str(string value) => $"'{value.Replace("'", "''")}'";

        public static string Eq(string left, string rightLiteral) => $"{left} eq {rightLiteral}";

        public static string And(params string[] parts) => string.Join(" and ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
    }

}
