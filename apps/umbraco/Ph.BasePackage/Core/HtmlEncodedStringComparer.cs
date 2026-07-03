using Umbraco.Cms.Core.Strings;

namespace Ph.BasePackage.Core
{
    /// <summary>
    /// Compares two instances of an HtmlEncodedString, allowing them to be sorted.
    /// </summary>
    public sealed class HtmlEncodedStringComparer : IComparer<IHtmlEncodedString>
    {
        private readonly StringComparison comparisonType;

        /// <summary>
        /// Initializes a new instance of the HtmlEncodedStringComparer class.
        /// </summary>
        /// <param name="comparisonType">Specifies the rules for string comparison.</param>
        public HtmlEncodedStringComparer(StringComparison comparisonType = StringComparison.Ordinal)
        {
            this.comparisonType = comparisonType;
        }

        /// <summary>
        /// Compares two <see cref="IHtmlEncodedString"/> objects.
        /// </summary>
        /// <param name="x">The first object to compare.</param>
        /// <param name="y">The second object to compare.</param>
        /// <returns>
        /// A value less than zero if <paramref name="x"/> is less than <paramref name="y"/>.
        /// Zero if <paramref name="x"/> equals <paramref name="y"/>.
        /// A value greater than zero if <paramref name="x"/> is greater than <paramref name="y"/>.
        /// </returns>
        public int Compare(IHtmlEncodedString? x, IHtmlEncodedString? y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return -1;
            if (y is null) return 1;

            string xString = x.ToString() ?? string.Empty;
            string yString = y.ToString() ?? string.Empty;

            return string.Compare(xString, yString, comparisonType);
        }
    }

}
