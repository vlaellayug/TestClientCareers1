using Microsoft.AspNetCore.Html;
using Ph.BasePackage.Core;
using System.Text;
using Umbraco.Cms.Core.Strings;

namespace Ph.BasePackage.Extensions
{
    public static class HtmlEncodingeExtensions
    {
        /// <summary>
        /// Converts output of a StringBuilder to an HTML string
        /// </summary>
        /// <param name="builder">This stringbuilder</param>
        /// <returns>An HTML string</returns>
        public static IHtmlContent ToHtmlString(this StringBuilder builder)
        {
            if (builder == null)
            {
                return HtmlString.Empty;
            }

            return new HtmlString(builder.ToString());
        }

        /// <summary>
        /// Converts output of a StringBuilder to an HTML encoded string
        /// </summary>
        /// <param name="builder">This stringbuilder</param>
        /// <returns>An HTML encoded string</returns>
        public static HtmlEncodedString ToHtmlEncodedString(this StringBuilder builder)
        {
            if (builder == null)
            {
                return EmptyHtmlEncodedString.Value;
            }

            return new HtmlEncodedString(builder.ToString());
        }
    }
}
