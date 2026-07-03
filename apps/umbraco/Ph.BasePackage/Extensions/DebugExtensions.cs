using System.Collections;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// Extension methods for de-buggering
    /// </summary>
    public static class DebugExtensions
    {
        private static readonly HtmlEncoder _enc = HtmlEncoder.Default;
        private static readonly ConcurrentDictionary<Type, PropertyDescriptorCollection> _propCache = new();

        private static string E(object? o) => _enc.Encode(o?.ToString() ?? "[NULL]");

        private static PropertyDescriptorCollection GetProps(object o) =>
            _propCache.GetOrAdd(o.GetType(), _ => TypeDescriptor.GetProperties(o));

        private static PropertyDescriptorCollection GetProps(Type t) =>
            _propCache.GetOrAdd(t, _ => TypeDescriptor.GetProperties(t));

        public static string ToDebugString(this object? obj)
        {
            if (obj == null) return "NULL";
            var sb = new StringBuilder();
            sb.Append(obj.GetType()).AppendLine().AppendLine();

            foreach (PropertyDescriptor d in GetProps(obj))
            {
                object? raw;
                try { raw = d.GetValue(obj); } catch (Exception ex) { raw = $"[error: {ex.Message}]"; }
                sb.AppendFormat("{0}: {1}  [{2}]\n", d.Name, raw ?? "[NULL]", d.PropertyType);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Outputs properties and values of an object as an HTML table
        /// </summary>
        /// <param name="obj">The object</param>
        /// <param name="maxNestedEnumerables">The maximum number of nested collections to iterate over when the property is Enumerable</param>
        /// <param name="maxCharsPerCell">The max chars per cell (defaults to 2000)</param>
        /// <returns>An HTML table</returns>
        public static IHtmlContent ToDebugHtml(this object? obj, int maxNestedEnumerables = 5, int maxCharsPerCell = 2000)
        {
            if (obj == null) return new HtmlString("<i>NULL</i>");

            var sb = new StringBuilder();
            sb.Append("<div class=\"table-responsive\">");
            sb.Append("<table class=\"table table-bordered table-sm table-striped\">");
            sb.AppendFormat("<caption class=\"caption-top\">{0}</caption>", E(obj.GetType()));
            sb.Append("<colgroup><col style='width:20%'><col style='width:60%'><col style='width:20%'></colgroup>");
            sb.Append("<thead class=\"table-dark\"><tr><th scope='col'>Property</th><th scope='col'>Value</th><th scope='col'>Type</th></tr></thead><tbody>");

            foreach (PropertyDescriptor d in GetProps(obj))
            {
                sb.Append("<tr>");
                sb.AppendFormat("<th scope='row'><strong>{0}</strong></th>", E(d.Name));

                WritePropertyData(maxNestedEnumerables, sb, obj, d, maxCharsPerCell); // writes the <td> for Value

                // Show declared type rather than runtime type of the value
                sb.AppendFormat("<td><code title=\"{0}\">{1}</code></td>", E(d.PropertyType.ToString()), E(d.PropertyType.Name));
                sb.Append("</tr>");
            }

            sb.Append("</tbody></table></div>");
            return new HtmlString(sb.ToString());
        }

        /// <summary>
        /// Outputs a collection of any type as an HTML table
        /// </summary>
        /// <typeparam name="T">The type</typeparam>
        /// <param name="collection">The collection to output</param>
        /// <param name="maxItems">The maximum items to iterate over (defaults to 100)</param>
        /// <param name="maxNestedEnumerables">The maximum number of nested collections to iterate over when the property is Enumerable</param>
        /// <returns>An HTML table</returns>
        public static IHtmlContent ToDebugCollectionHtml<T>(this IEnumerable<T>? collection, int maxItems = 100, int maxNestedEnumerables = 5, int maxCharsPerCell = 2000)
        {
            if (collection == null) return new HtmlString("<p class=\"alert alert-danger\"><i>The collection is NULL!</i></p>");

            // Materialize once & cap
            var list = collection.Take(maxItems).ToList();
            if (list.Count == 0) return new HtmlString("<p class=\"alert alert-warning\"><i>The Collection Is Empty!</i></p>");

            var first = list[0];
            var sb = new StringBuilder();
            sb.Append("<div class=\"table-responsive\">");
            sb.Append("<table class=\"table table-bordered table-sm table-striped\">");
            sb.AppendFormat("<caption class=\"caption-top\">{0}</caption>", E(typeof(T).Name + " Collection"));
            sb.Append("<thead><tr>");

            if (first != null)
            {
                var props = GetProps(first.GetType());
                if (props.Count == 1 && first is string)
                {
                    sb.Append("<th>String</th><th>Length</th>");
                }
                else
                {
                    foreach (PropertyDescriptor p in props)
                    {
                        sb.AppendFormat("<th>{0}<br /><code title=\"{1}\">{2}</code></th>", E(p.DisplayName), E(p.PropertyType.ToString()), E(p.PropertyType.Name));
                    }
                }
                sb.Append("</tr></thead><tbody>");

                foreach (var item in list)
                {
                    var rowProps = item != null ? GetProps(item) : null;
                    sb.Append("<tr>");

                    if (rowProps != null && rowProps.Count == 1 && item is string s)
                    {
                        sb.AppendFormat("<td>{0}</td><td>{1}</td>", E(s), s.Length);
                    }
                    else if (rowProps != null)
                    {
                        foreach (PropertyDescriptor p in rowProps)
                            WritePropertyData(maxNestedEnumerables, sb, item, p, maxCharsPerCell);
                    }

                    sb.Append("</tr>");
                }

                sb.Append("</tbody></table></div>");

                var suffix = (collection is ICollection<T> ic && ic.Count > list.Count) || list.Count == maxItems
                    ? " (truncated)"
                    : "";

                sb.AppendFormat("<p class=\"text-center\">Showing {0} item(s){1}</p>", list.Count, suffix);
            }

            return new HtmlString(sb.ToString());
        }


        /// <summary>
        /// Outputs properties and values of published Umbraco content as an HTML table
        /// </summary>
        /// <param name="content">The content</param>
        /// <param name="culture">The optional culture</param>
        /// <returns>An HTML table</returns>
        public static IHtmlContent ToDebugHtml(this IPublishedContent? content, string? culture = null, string? segment = null, int maxDepth = 2, int maxItemsPerEnumerable = 10, int maxCharsPerCell = 2000)
        {
            if (content == null) return new HtmlString("<i>NULL</i>");

            var sb = new StringBuilder();
            sb.Append("<div class=\"table-responsive\">");

            // --- Header table with key metadata -----------------------------
            sb.Append("<table class=\"table table-bordered table-sm table-striped\">");
            sb.AppendFormat("<caption class=\"caption-top\">{0} <small class=\"text-muted\">({1})</small></caption>",
                E(content.Name(culture)), E(content.ContentType.Alias));
            sb.Append("<thead class=\"table-dark\"><tr><th scope=\"col\">Property</th><th scope=\"col\">Value</th><th scope=\"col\">Type</th></tr></thead>");
            sb.Append("<tbody>");

            AddRow(sb, "Id", content.Id, typeof(int));
            AddRow(sb, "Key", content.Key, typeof(Guid));
            AddRow(sb, "ContentType", content.ContentType.Alias, typeof(string));
            AddRow(sb, "Url", content.Url(culture), typeof(string));
            AddRow(sb, "Path", content.Path, typeof(string));
            AddRow(sb, "CreateDate", content.CreateDate, typeof(DateTime));
            AddRow(sb, "UpdateDate", content.UpdateDate, typeof(DateTime));
            AddRow(sb, "Cultures", string.Join(", ", content.Cultures.Select(c => c.Key)), typeof(IEnumerable<string>));

            sb.Append("</tbody></table></div>");

            // --- Properties table ------------------------------------------
            sb.Append("<div class=\"table-responsive\">");
            sb.Append("<table class=\"table table-bordered table-sm table-striped\">");
            sb.Append("<caption class=\"caption-top\">Content Properties</caption>");
            sb.Append("<thead class=\"table-dark\"><tr><th scope=\"col\">Alias</th><th scope=\"col\">Value</th><th scope=\"col\">Type</th></tr></thead>");
            sb.Append("<tbody>");

            foreach (var prop in content.Properties)
            {
                object? value = null;
                try
                {
                    value = content.Value(prop.Alias, culture, segment);
                }
                catch (Exception ex)
                {
                    value = $"[error: {ex.Message}]";
                }

                sb.Append("<tr>");
                sb.AppendFormat("<th scope=\"row\"><strong>{0}</strong></th>", E(prop.Alias));
                sb.Append(RenderValueCell(value, depth: 0, maxDepth, maxItemsPerEnumerable, maxCharsPerCell));
                var typeName = value?.GetType()?.Name ?? "";
                var typeFull = value?.GetType()?.ToString() ?? "";
                sb.AppendFormat("<td><code title=\"{0}\">{1}</code></td>", E(typeFull), E(typeName));
                sb.Append("</tr>");
            }

            sb.Append("</tbody></table></div>");
            return new HtmlString(sb.ToString());

            // -------- local helpers ----------------------------------------
            void AddRow(StringBuilder b, string name, object? val, Type type)
            {
                b.Append("<tr>");
                b.AppendFormat("<th scope=\"row\"><strong>{0}</strong></th>", E(name));
                b.Append(RenderScalarCell(val, maxCharsPerCell));
                b.AppendFormat("<td><code title=\"{0}\">{1}</code></td>", E(type.ToString()), E(type.Name));
                b.Append("</tr>");
            }
        }

        private static string RenderScalar(string? s, int maxCharsPerCell)
        {
            s ??= "[NULL]";
            var clipped = s.Length > maxCharsPerCell ? s[..maxCharsPerCell] + "… (truncated)" : s;
            return $"<div style=\"max-width:100%; max-height:300px; overflow:auto\" title=\"{E(s)}\">{E(clipped)}</div>";
        }

        private static string RenderScalarCell(object? val, int maxCharsPerCell)
            => $"<td>{RenderScalar(val?.ToString(), maxCharsPerCell)}</td>";

        private static string RenderValueCell(object? value, int depth, int maxDepth, int maxItemsPerEnumerable, int maxCharsPerCell)
        {
            // Null or scalar
            if (value is null || value is string || value.GetType().IsPrimitive || value is decimal or DateTime or Guid)
            {
                return RenderScalarCell(value, maxCharsPerCell);
            }

            // Dictionaries (friendlier than flat enumerables)
            if (value is IDictionary dict)
            {
                var inner = new StringBuilder();
                inner.Append("<div class=\"table-responsive my-1\"><table class=\"table table-bordered table-sm\"><thead class=\"table-dark\"><tr><th>Key</th><th>Value</th></tr></thead><tbody>");
                int shown = 0;
                foreach (DictionaryEntry kv in dict)
                {
                    if (shown++ >= maxItemsPerEnumerable)
                    {
                        inner.Append("<tr><td colspan='2'><small>… [more not shown]</small></td></tr>");
                        break;
                    }
                    inner.Append("<tr>");
                    inner.AppendFormat("<th scope='row'><small>{0}</small></th>", E(kv.Key));
                    inner.Append(RenderValueCell(kv.Value, depth + 1, maxDepth, maxItemsPerEnumerable, maxCharsPerCell));
                    inner.Append("</tr>");
                }
                if (shown == 0) inner.Append("<tr><td colspan='2'><code>[EMPTY]</code></td></tr>");
                inner.Append("</tbody></table></div>");
                return $"<td>{inner}</td>";
            }

            // Nested IPublishedContent / IPublishedElement
            if (value is IPublishedContent nestedContent)
            {
                return $"<td>{RenderNestedContentTable(nestedContent, depth, maxDepth, maxItemsPerEnumerable, maxCharsPerCell)}</td>";
            }
            if (value is IPublishedElement nestedElement)
            {
                return $"<td>{RenderNestedElementTable(nestedElement, depth, maxDepth, maxItemsPerEnumerable, maxCharsPerCell)}</td>";
            }

            // Enumerables
            if (value is IEnumerable seq && value is not string)
            {
                var sb = new StringBuilder();
                sb.Append("<div style=\"max-width:100%; max-height:300px; overflow:auto\">");

                int i = 0;
                foreach (var item in seq)
                {
                    if (i++ >= maxItemsPerEnumerable)
                    {
                        sb.Append("<small>… [more not shown]</small>");
                        break;
                    }

                    if (item is IPublishedContent ic)
                        sb.Append(RenderNestedContentTable(ic, depth, maxDepth, maxItemsPerEnumerable, maxCharsPerCell));
                    else if (item is IPublishedElement ie)
                        sb.Append(RenderNestedElementTable(ie, depth, maxDepth, maxItemsPerEnumerable, maxCharsPerCell));
                    else
                        sb.AppendFormat("<div><small>{0}</small></div>", E(item?.ToString() ?? "<code>[NULL]</code>"));
                }

                if (i == 0) sb.Append("<code>[EMPTY]</code>");
                sb.Append("</div>");
                return $"<td>{sb}</td>";
            }

            // Fallback object
            return RenderScalarCell(value, maxCharsPerCell);

            // ---- nested renderers -----------------------------------------
            string RenderNestedContentTable(IPublishedContent c, int d, int md, int maxItems, int maxChars)
            {
                if (d >= md) return $"<div><small>{E(c.Name())} … (max depth)</small></div>";

                var sb = new StringBuilder();
                sb.Append("<div class=\"table-responsive my-1\">");
                sb.Append("<table class=\"table table-bordered table-sm\">");
                sb.AppendFormat("<caption class=\"caption-top\">{0} <small class=\"text-muted\">({1})</small></caption>",
                    E(c.Name()), E(c.ContentType.Alias));
                sb.Append("<thead class=\"table-dark\"><tr><th scope=\"col\">Alias</th><th scope=\"col\">Value</th></tr></thead><tbody>");

                foreach (var p in c.Properties.Take(maxItems))
                {
                    object? v = null;
                    try { v = c.Value(p.Alias); } catch (Exception ex) { v = $"[error: {ex.Message}]"; }

                    sb.Append("<tr>");
                    sb.AppendFormat("<th scope=\"row\">{0}</th>", E(p.Alias));
                    sb.Append(RenderValueCell(v, d + 1, md, maxItems, maxChars));
                    sb.Append("</tr>");
                }

                sb.Append("</tbody></table></div>");
                return sb.ToString();
            }

            string RenderNestedElementTable(IPublishedElement e, int d, int md, int maxItems, int maxChars)
            {
                if (d >= md) return $"<div><small>{E(e.ContentType.Alias)} … (max depth)</small></div>";

                var sb = new StringBuilder();
                sb.Append("<div class=\"table-responsive my-1\">");
                sb.Append("<table class=\"table table-bordered table-sm\">");
                sb.AppendFormat("<caption class=\"caption-top\">Element <small class=\"text-muted\">({0})</small></caption>",
                    E(e.ContentType.Alias));
                sb.Append("<thead class=\"table-dark\"><tr><th scope=\"col\">Alias</th><th scope=\"col\">Value</th></tr></thead><tbody>");

                foreach (var p in e.Properties.Take(maxItems))
                {
                    object? v = null;
                    try { v = e.Value(p.Alias); } catch (Exception ex) { v = $"[error: {ex.Message}]"; }

                    sb.Append("<tr>");
                    sb.AppendFormat("<th scope=\"row\">{0}</th>", E(p.Alias));
                    sb.Append(RenderValueCell(v, d + 1, md, maxItems, maxChars));
                    sb.Append("</tr>");
                }

                sb.Append("</tbody></table></div>");
                return sb.ToString();
            }
        }

        private static void WritePropertyData(int maxNestedEnumerables, StringBuilder output, object? item, PropertyDescriptor prop, int maxCharsPerCell = 2000)
        {
            bool isEnumerableLike =
                prop.PropertyType != typeof(string) &&
                typeof(IEnumerable).IsAssignableFrom(prop.PropertyType);

            if (prop.PropertyType.IsArray || isEnumerableLike)
            {
                output.Append("<td>");
                object? propVal = null;
                try { propVal = prop.GetValue(item); } catch { /* swallow */ }

                if (propVal is IEnumerable seq)
                {
                    int cnt = 0;
                    foreach (var v in seq)
                    {
                        if (cnt++ >= maxNestedEnumerables)
                        {
                            output.Append("<small>… [more not shown]</small>");
                            break;
                        }
                        output.AppendFormat("<small>{0}</small><br />", E(v));
                    }
                    if (cnt == 0) output.Append("<code>[EMPTY]</code>");
                }
                else
                {
                    output.Append("<code>[NULL]</code>");
                }

                output.Append("</td>");
            }
            else
            {
                object? val;
                try { val = prop.GetValue(item) ?? "[NULL]"; }
                catch (Exception ex) { val = $"[error: {ex.Message}]"; }

                var s = val?.ToString() ?? "[NULL]";
                var clipped = s.Length > maxCharsPerCell ? s[..maxCharsPerCell] + "… (truncated)" : s;

                output.AppendFormat("<td><div style=\"max-width:100%; max-height:200px; overflow:auto\" title=\"{0}\">{1}</div></td>", E(s), E(clipped));
            }
        }
    }
}