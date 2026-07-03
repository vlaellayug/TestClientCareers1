namespace Ph.ContentApi.Services.Search
{
    /// <summary>
    /// Constants for search functionality including allowed fields and formatting.
    /// </summary>
    public static class SearchConstants
    {
        public const string IdFieldName = "__Key";

        /// <summary>
        /// Filter field names that are allowed in search queries.
        /// </summary>
        public static class FilterFields
        {
            public const string ContentType = "contentType";
            public const string Name = "name";
        }

        /// <summary>
        /// Sort field names that are allowed in search queries.
        /// </summary>
        public static class SortFields
        {
            public const string Name = "name";
            public const string CreateDate = "createDate";
            public const string UpdateDate = "updateDate";
        }

        /// <summary>
        /// Sort direction values.
        /// </summary>
        public static class SortDirections
        {
            public const string Ascending = "asc";
            public const string Descending = "desc";
        }

        /// <summary>
        /// Formatting constants for search parameters.
        /// </summary>
        public static class Formatting
        {
            public const char Delimiter = ':';
            public const int ExpectedPartsCount = 2;
        }

        public static class FetchTypes
        {
            public const string Ancestors = "ancestors";
            public const string Children = "children";
            public const string Descendants = "descendants";
        }
        /// <summary>
        /// Fetch parameter values for including related content.
        /// </summary>
        public static class FetchValues
        {
            public const string AncestorsId = "ancestors:id";
            public const string AncestorsPath = "ancestors:path";
            public const string ChildrenId = "children:id";
            public const string ChildrenPath = "children:path";
            public const string DescendantsId = "descendants:id";
            public const string DescendantsPath = "descendants:path";
        }
    }
}