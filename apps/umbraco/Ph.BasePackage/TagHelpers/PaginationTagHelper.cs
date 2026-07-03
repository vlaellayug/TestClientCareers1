using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Core;
using Ph.BasePackage.Helpers;

namespace Ph.BasePackage.TagHelpers
{
    [HtmlTargetElement("pagination", Attributes = "paging")]
    public sealed class PaginationTagHelper : TagHelper
    {
        private readonly HttpContext httpContext;

        public PaginationTagHelper(IHttpContextAccessor httpContextAccessor, IOptions<PaginationConfig> settings)
        {
            this.httpContext = httpContextAccessor.HttpContext ?? throw new ArgumentNullException(nameof(httpContextAccessor), "An HTTP context is required for this helper to work");
            this.Settings ??= settings.Value;
        }

        /// <summary>
        /// Get or set the pagination details
        /// </summary>
        public IPaginateable? Paging { get; set; }

        /// <summary>
        /// Get or set the pagination settings
        /// </summary>
        public PaginationConfig Settings { get; set; }

        /// <summary>
        /// Set an optional anchor
        /// </summary>
        public string? Anchor { get; set; }

        /// <summary>
        /// Set an optional window size 
        /// </summary>
        public int? Window { get; set; }

        /// <summary>
        /// Gets whether to add no-follow to links
        /// </summary>
        public bool NoFollow { get; set; }

        public override void Process(TagHelperContext context, TagHelperOutput output)
        {
            if (this.Paging is null || this.Paging.TotalPages <= 1)
            {
                output.SuppressOutput();
                return;
            }

            output.TagName = null;
            output.TagMode = TagMode.StartTagAndEndTag;

            string pageParam = string.IsNullOrWhiteSpace(this.Settings.PageParameterName)
                ? "page"
                : this.Settings.PageParameterName;

            string? anchor = this.Anchor ?? this.Settings.Anchor;
            int window = this.Window ?? this.Settings.Window;

            var request = this.httpContext.Request;
            string baseHref = new Uri(request.GetDisplayUrl()).GetLeftPart(UriPartial.Path);

            int range = window * 2;
            int start = Math.Max(this.Paging.CurrentPage - window, 1);
            int end = start + range;
            if (end > this.Paging.TotalPages)
            {
                end = this.Paging.TotalPages;
                start = Math.Max(end - range, 1);
            }

            QueryStringHelper queryHelper = new(request.Query);
            foreach (var key in this.Settings.QueryStringParamsToIgnore)
            {
                queryHelper.Remove(key);
            }

            // ensure we also ignore the page param if not already listed
            if (!this.Settings.QueryStringParamsToIgnore.Contains(pageParam, StringComparer.OrdinalIgnoreCase))
            {
                queryHelper.Remove(pageParam);
            }

            var baseQuery = queryHelper.ToString(removeEmpty: true).TrimStart('?').TrimEnd('&');
            bool hasBaseQuery = !string.IsNullOrEmpty(baseQuery);

            var list = new HtmlContentBuilder();

            if (!string.IsNullOrEmpty(this.Settings.OuterHtmlStart))
            {
                list.AppendHtmlLine(this.Settings.OuterHtmlStart);
            }

            list.AppendHtmlLine("<nav aria-label=\"Pagination\">");
            list.AppendHtml($"<ul class=\"{this.Settings.PagingCssClass}\">");

            // local helpers
            string BuildUrl(int page)
            {
                if (page <= 1)
                {
                    return hasBaseQuery ? $"{baseHref}?{baseQuery}" : baseHref;
                }

                var qs = hasBaseQuery ? $"?{pageParam}={page}&{baseQuery}" : $"?{pageParam}={page}";
                return $"{baseHref}{qs}";
            }

            string AppendAnchor(string href)
            {
                if (string.IsNullOrWhiteSpace(anchor)) return href;
                return href + "#" + Uri.EscapeDataString(anchor);
            }

            // Prev
            if (this.Paging.HasPreviousPage)
            {
                var href = AppendAnchor(BuildUrl(this.Paging.CurrentPage - 1));
                var li = CreateListHref(
                    href: href,
                    rel: "prev",
                    title: "Previous page",
                    text: this.Settings.PrevText,
                    cssClass: this.Settings.PrevCssClass,
                    addSpan: false,
                    noFollow: this.NoFollow);
                list.AppendHtml(li);
            }
            else if (this.Settings.AlwaysShowPrevAndNext)
            {
                var li = CreateListElement(this.Settings.PrevText, // text
                    extraCssClass: $"page-prev page-item {this.Settings.DisabledCssClass}");
                list.AppendHtml(li);
            }

            // First + leading ellipsis
            if (this.Settings.ShowFirstLast && start > 1)
            {
                var href = AppendAnchor(BuildUrl(1));
                var li = CreateListHref(href, rel: "first", title: "First page", text: "1", cssClass: null, addSpan: false, noFollow: this.NoFollow);
                list.AppendHtml(li);

                if (start > 2)
                {
                    list.AppendHtml("<li class=\"page-item disabled ellipsis\"><span class=\"page-link\">…</span></li>");
                }
            }

            // Window
            for (int p = start; p <= end; p++)
            {
                string? active = (p == this.Paging.CurrentPage) ? this.Settings.ActiveCssClass : null;
                var href = AppendAnchor(BuildUrl(p));

                // Active gets aria-current="page"
                var li = CreateListHref(
                    href: href,
                    rel: null,
                    title: $"Page {p}",
                    text: p.ToString(),
                    cssClass: active,
                    addSpan: false,
                    noFollow: this.NoFollow,
                    activeCssClass: this.Settings.ActiveCssClass);
                list.AppendHtml(li);
            }

            // trailing ellipsis + Last
            if (this.Settings.ShowFirstLast && end < this.Paging.TotalPages)
            {
                if (end < this.Paging.TotalPages - 1)
                    list.AppendHtml("<li class=\"page-item disabled ellipsis\"><span class=\"page-link\">…</span></li>");

                var href = AppendAnchor(BuildUrl(this.Paging.TotalPages));
                var li = CreateListHref(href, rel: "last",
                                        title: $"Last page {this.Paging.TotalPages}",
                                        text: this.Paging.TotalPages.ToString(),
                                        cssClass: null, addSpan: false, noFollow: this.NoFollow);
                list.AppendHtml(li);
            }

            // Next
            if (this.Paging.HasNextPage)
            {
                var href = AppendAnchor(BuildUrl(this.Paging.CurrentPage + 1));
                var li = CreateListHref(
                    href, rel: "next",
                    title: "Next page",
                    text: this.Settings.NextText,
                    cssClass: this.Settings.NextCssClass,
                    addSpan: false, noFollow: this.NoFollow);
                list.AppendHtml(li);
            }
            else if (this.Settings.AlwaysShowPrevAndNext)
            {
                var li = CreateListElement(this.Settings.NextText, extraCssClass: $"page-next page-item {this.Settings.DisabledCssClass}");
                list.AppendHtml(li);
            }

            list.AppendHtmlLine("</ul>");
            list.AppendHtmlLine("</nav>");

            if (!string.IsNullOrEmpty(this.Settings.OuterHtmlEnd))
            {
                list.AppendHtmlLine(this.Settings.OuterHtmlEnd);
            }

            output.Content.SetHtmlContent(list);
        }

        private static TagBuilder CreateListElement(string text, string? extraCssClass = null)
        {
            var li = new TagBuilder("li");
            li.AddCssClass("page-item");

            if (!string.IsNullOrWhiteSpace(extraCssClass))
            {
                li.AddCssClass(extraCssClass);
            }

            var span = new TagBuilder("span");
            span.AddCssClass("page-link");
            span.InnerHtml.SetHtmlContent(text);
            li.InnerHtml.SetHtmlContent(span);
            return li;
        }

        private static TagBuilder CreateListHref(string href, string? rel, string title, string text, string? cssClass = null, bool addSpan = false, bool noFollow = false, string? activeCssClass = "active")
        {
            var li = new TagBuilder("li");
            li.AddCssClass("page-item");

            if (!string.IsNullOrWhiteSpace(cssClass))
            {
                li.AddCssClass(cssClass);
            }

            var a = new TagBuilder("a");
            a.AddCssClass("page-link");

            // rel composition
            if (noFollow)
            {
                rel = string.IsNullOrEmpty(rel) ? "nofollow" : $"{rel} nofollow";
            }

            if (!string.IsNullOrEmpty(rel))
            {
                a.Attributes["rel"] = rel;
            }

            a.Attributes["href"] = href;

            if (!string.IsNullOrEmpty(title))
            {
                a.Attributes["aria-label"] = title;
            }

            // aria-current on active
            if (!string.IsNullOrEmpty(activeCssClass) && !string.IsNullOrEmpty(cssClass) &&
                string.Equals(cssClass, activeCssClass, StringComparison.OrdinalIgnoreCase))
            {
                a.Attributes["aria-current"] = "page";
            }

            if (addSpan)
            {
                var span = new TagBuilder("span");
                span.InnerHtml.SetHtmlContent(text);
                a.InnerHtml.SetHtmlContent(span.ToString() ?? string.Empty);
            }
            else
            {
                a.InnerHtml.SetHtmlContent(text);
            }

            li.InnerHtml.SetHtmlContent(a);
            return li;
        }
    }
}
