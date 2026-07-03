using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Strings;

namespace Ph.BasePackage.Email
{
    public interface IEmailBuilder
    {
        bool AddEmptyFields { get; set; }

        string EmailBody { get; }

        IOptions<EmailBuilderConfig> Settings { get; }

        void AddBreak();
        void AddEmailField(string name, object email);

        void AddEmailField(string name, string email);

        void AddField(string name, IHtmlContent html);

        void AddField(string name, IHtmlEncodedString html);

        void AddField(string name, object value);

        void AddField(string name, string value, bool htmlEncode = true);

        void AddFormModel<T>(T formModel);

        void AddHeading(string text);

        void AddHtml(string html);

        void AddImage(Uri baseUrl, string relativeImagePath, int width, int height, string altText, string align = "left", string style = "margin:10px", string? relativeHref = null);

        void AddText(IHtmlContent text);

        void AddText(string text, bool htmlEncode = true);

        void AddUrlField(string name, string url);

        void AddUrlField(string name, string url, string text);

        void AddUrlField(string name, Uri url);

        void Clear();

        string GetTemplate();

        void SetTemplate(string template);

        string ToString();
    }
}