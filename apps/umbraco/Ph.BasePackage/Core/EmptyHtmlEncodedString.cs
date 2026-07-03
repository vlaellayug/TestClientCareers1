using Umbraco.Cms.Core.Strings;

namespace Ph.BasePackage.Core
{
    public static class EmptyHtmlEncodedString
    {
        private static readonly HtmlEncodedString emptyHtmlEncodedString = new(string.Empty);

        /// <summary>
        /// Gets the empty HTML encoded string value
        /// </summary>
        public static HtmlEncodedString Value => emptyHtmlEncodedString;
    }
}
