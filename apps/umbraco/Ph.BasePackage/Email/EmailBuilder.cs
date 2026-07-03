using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Ph.BasePackage.Configuration;
using Umbraco.Cms.Core.Extensions;
using Umbraco.Cms.Core.Strings;

namespace Ph.BasePackage.Email
{
    /// <summary>
    /// Helper class for constructing an HTML email body. It uses Old Skool HTML for widest mail client compliance.
    /// </summary>
    public class EmailBuilder : IEmailBuilder
    {
        private readonly StringBuilder _emailBody = new();
        private string? _template;
        private readonly IWebHostEnvironment hostEnvironment;
        private readonly ILogger<EmailBuilder> logger;

        /// <summary>
        /// Get the email body placeholder string
        /// </summary>
        public const string EmailBodyPlaceHolder = "{{EMAIL_BODY}}";

        /// <summary>
        /// Creates a new instance of the EmailBuilder class, passing in the relative path of the email template
        /// <param name="settings">Any additional settings used to style the email.</param>
        /// </summary>
        public EmailBuilder(IWebHostEnvironment hostEnvironment, IOptions<EmailBuilderConfig> settings, ILogger<EmailBuilder> logger)
        {
            this.hostEnvironment = hostEnvironment ?? throw new ArgumentNullException(nameof(hostEnvironment));
            this.Settings = settings ?? throw new ArgumentNullException(nameof(settings), "The settings you have passed to the EmailBuilder are null. This isn't a good idea...");
            this.logger = logger;
        }

        /// <summary>
        /// Clears the email body
        /// </summary>
        public virtual void Clear() => _emailBody.Clear();

        public virtual string GetTemplate()
        {
            if (string.IsNullOrEmpty(_template))
            {
                string templatePath = this.hostEnvironment.MapPathContentRoot(Settings.Value.TemplatePath);

                if (File.Exists(templatePath))
                {
                    try
                    {
                        _template = File.ReadAllText(templatePath, Encoding.UTF8);

                        if (!_template.Contains(EmailBodyPlaceHolder))
                        {
                            logger.LogError("The email template does not contain the placeholder '{Placeholder}'.", EmailBodyPlaceHolder);
                            throw new FormatException($"The email template must contain the placeholder '{EmailBodyPlaceHolder}'.");
                        }
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "Failed to read the email template from path: {TemplatePath}. Using fallback template.", templatePath);
                        _template = fallbackTemplate;
                    }
                }
                else
                {
                    logger.LogWarning("Template file not found at path: {TemplatePath}. Using fallback template.", templatePath);
                    _template = fallbackTemplate;
                }
            }

            return _template;
        }

        public virtual void SetTemplate(string template) => _template = template ?? _template;

        /// <summary>
        /// Get the constructed HTML email body
        /// </summary>
        public virtual string EmailBody => (_template ?? GetTemplate()).Replace(EmailBodyPlaceHolder, _emailBody.ToString()).ToString();

        /// <summary>
        /// Get or set whether to add fields that are have no value to the email
        /// </summary>
        public bool AddEmptyFields { get; set; }

        /// <summary>
        /// Get or set the settings used to style the email
        /// </summary>
        public IOptions<EmailBuilderConfig> Settings { get; private set; }

        /// <summary>
        /// Adds all the properties of an object that are decorated with the [EmailBody] attribute
        /// </summary>
        /// <typeparam name="T">The type of the object</typeparam>
        /// <param name="formModel">The form model instance</param>
        public virtual void AddFormModel<T>(T formModel)
        {
            if (formModel == null)
            {
                throw new ArgumentNullException(nameof(formModel), "The form model you passed to the AddFormModel method of the EmailBuilder was null. Oops!");
            }

            Type formModelType = typeof(T);

            foreach (var prop in formModelType.GetProperties().Where(prop => Attribute.IsDefined(prop, typeof(EmailBodyAttribute))))
            {
                if (prop != null)
                {
                    var value = prop.GetValue(formModel, null);
                    if (value != null)
                    {
                        string displayName = prop.Name;

                        if (prop.GetCustomAttributes(typeof(DisplayAttribute), true).FirstOrDefault() is DisplayAttribute displayAttribute)
                        {
                            displayName = displayAttribute?.Name ?? string.Empty;
                        }

                        AddField(displayName, value);
                    }
                }
            }
        }

        /// <summary>
        /// Adds a URL field to the email
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="url">The URL</param>
        /// <param name="text">The text link</param>
        public virtual void AddUrlField(string name, string url, string text)
        {
            string href = string.Format("<a href=\"{0}\">{1}</a>", url, text);
            AddField(name, href, false);
        }

        /// <summary>
        /// Adds a URL field to the email
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="url">The URL</param>
        public virtual void AddUrlField(string name, string url)
        {
            AddUrlField(name, url, url);
        }

        /// <summary>
        /// Adds a URL field to the email
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="url">The URL</param>
        public virtual void AddUrlField(string name, Uri url)
        {
            AddUrlField(name, url.ToString(), url.ToString());
        }

        /// <summary>
        /// Adds an HTML field to the email
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="html">The value of the field</param>
        public virtual void AddField(string name, IHtmlContent html)
        {
            AddField(name, html.ToString() ?? string.Empty, false);
        }

        /// <summary>
        /// Adds an HTML field to the email
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="html">The value of the field</param>
        public virtual void AddField(string name, IHtmlEncodedString html)
        {
            AddField(name, html.ToString() ?? string.Empty, false);
        }

        /// <summary>
        /// Adds a field of any type (convertible ToString())
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="value">The value of the field</param>
        public virtual void AddField(string name, object value)
        {
            AddField(name, value.ToString() ?? string.Empty);
        }

        /// <summary>
        /// Adds an email field to the email
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="email">The email address</param>
        public virtual void AddEmailField(string name, string email)
        {
            AddField(name, string.Format("<a href=\"mailto:{0}\">{0}</a>", email), false);
        }

        /// <summary>
        /// Adds an email field to the email
        /// </summary>
        /// <param name="name">The name of the field</param>
        /// <param name="email">The email address</param>
        public virtual void AddEmailField(string name, object email)
        {
            AddEmailField(name, email.ToString() ?? string.Empty);
        }

        /// <summary>
        /// Add a new field to the email
        /// </summary>
        /// <param name="name">The name of the field to display</param>
        /// <param name="value">The value of the field</param>
        /// <param name="htmlEncode">Whether to HTML encode values (default is true)</param>
        public virtual void AddField(string name, string value, bool htmlEncode = true)
        {
            if (!AddEmptyFields && string.IsNullOrWhiteSpace(value))
            {
                return;
            }

            if (htmlEncode)
            {
                name = WebUtility.HtmlEncode(name);
                value = WebUtility.HtmlEncode(value).Replace("\n", "<br />");
            }

            _emailBody.AppendLine("<tr valign=\"top\">");

            _emailBody.AppendFormat("	<td width=\"20%\"><span style=\"color:{0};font-family:{1};font-size:{2};line-height:150%\"><b>{3}:</b></span></td>\n",
                Settings.Value.SecondaryColour,
                Settings.Value.FontFamily,
                Settings.Value.FontSize,
                name);

            _emailBody.AppendFormat("	<td width=\"80%\" ><span style=\"color:{0};font-family:{1};font-size:{2};line-height:150%\">{3}</span></td>\n",
                Settings.Value.PrimaryColour,
                Settings.Value.FontFamily,
                Settings.Value.FontSize,
                value);

            _emailBody.AppendLine("</tr>");
        }

        /// <summary>
        /// Add a new paragraph of text to the email
        /// </summary>
        /// <param name="text">The text to add</param>
        /// <param name="htmlEncode">Whether to HTML encode values (default is true)</param>
        public virtual void AddText(string text, bool htmlEncode = true)
        {
            if (htmlEncode)
            {
                text = WebUtility.HtmlEncode(text);
            }

            _emailBody.AppendLine("<tr valign=\"top\">");

            _emailBody.AppendFormat("	<td colspan=\"2\"><span style=\"color:{0};font-family:{1};font-size:{2};line-height:150%\">{3}</span><br /><br /></td>\n",
                Settings.Value.PrimaryColour,
                Settings.Value.FontFamily,
                Settings.Value.FontSize,
                text);

            _emailBody.AppendLine("</tr>");
        }

        /// <summary>
        /// Adds a new paragraph of unencoded HTML text
        /// </summary>
        /// <param name="text">The HTML content</param>
        public virtual void AddText(IHtmlContent text)
        {
            AddText(text.ToString() ?? string.Empty, false);
        }

        /// <summary>
        /// Adds a heading to the email
        /// </summary>
        /// <param name="text">The heading text</param>
        public virtual void AddHeading(string text)
        {
            _emailBody.AppendLine("<tr valign=\"top\">");

            _emailBody.AppendFormat("	<td colspan=\"2\"><strong style=\"color:{0};font-family:{1};font-size:{2};line-height:220%\">{3}</strong></td>\n",
                Settings.Value.HeadingColour,
                Settings.Value.FontFamily,
                Settings.Value.HeadingFontSize,
                WebUtility.HtmlEncode(text));

            _emailBody.AppendLine("</tr>");
        }

        /// <summary>
        /// Adds a horizontal-rule break to the email
        /// </summary>
        public virtual void AddBreak()
        {
            _emailBody.AppendLine("<tr valign=\"top\">");
            _emailBody.AppendFormat("	<td colspan=\"2\"><hr style=\"border:none;background-color:{0};color:{0};height:1px\"></td>\n", Settings.Value.HorizontalRuleColour);
            _emailBody.AppendLine("</tr>");
        }

        /// <summary>
        /// Adds an image to the email. By default this is left.
        /// </summary>
        /// <param name="baseUrl">The site base URL</param>
        /// <param name="relativeImagePath">The relative path to the image eg. /images/logo.png</param>
        /// <param name="width">The width of the image</param>
        /// <param name="height">The height of the image</param>
        /// <param name="altText">The alternative text</param>
        /// <param name="align">The alignment style eg. "center", "left", "right"</param>
        /// <param name="style">Optional extra style - defaults to margin:10px</param>
        /// <param name="relativeHref">Optional relative URL to add as link to image</param>
        public virtual void AddImage(Uri baseUrl, string relativeImagePath, int width, int height, string altText, string align = "left", string style = "margin:10px", string? relativeHref = null)
        {
            _emailBody.AppendLine("<tr valign=\"middle\">");

            var imageUrl = new Uri(baseUrl, relativeImagePath);

            if (!string.IsNullOrEmpty(relativeHref))
            {
                var linkUrl = new Uri(baseUrl, relativeHref);

                _emailBody.AppendFormat("	<td colspan=\"2\" align=\"{0}\" style=\"{1}\"><p><a href=\"{6}\" target=\"_blank\"><img src=\"{2}\" width=\"{3}\" height=\"{4}\" alt=\"{5}\"></img></a></p></td>\n",
                    align,
                    style,
                    imageUrl,
                    width.ToString(),
                    height.ToString(),
                    altText,
                    linkUrl
                    );
            }
            else
            {
                _emailBody.AppendFormat("	<td colspan=\"2\" align=\"{0}\" style=\"{1}\"><p><img src=\"{2}\" width=\"{3}\" height=\"{4}\" alt=\"{5}\"></img></p></td>\n",
                    align,
                    style,
                    imageUrl,
                    width.ToString(),
                    height.ToString(),
                    altText
                    );
            }

            _emailBody.AppendLine("</tr>");
        }

        /// <summary>
        /// Adds raw HTML to the email
        /// </summary>
        /// <param name="html">The HTML to add</param>
        public virtual void AddHtml(string html)
        {
            if (string.IsNullOrEmpty(html))
            {
                return;
            }

            _emailBody.AppendLine("<tr valign=\"top\">");
            _emailBody.AppendFormat("	<td colspan=\"2\">{0}</td>\n", html);
            _emailBody.AppendLine("</tr>");
        }

        /// <summary>
        /// Gets the constructed email body
        /// </summary>
        /// <returns>The email bodyt</returns>
        public override string ToString() => EmailBody;

        private static readonly string fallbackTemplate = @"<!DOCTYPE>
        <html>
        <head>
	        <meta http-equiv=""Content-Type"" content=""text/html; charset=UTF-8""/>
	        <meta name = ""viewport"" content=""width=device-width, initial-scale=1.0""/>
        </head>
        <body>
	        <table border =""0"" cellpadding=""0"" cellspacing=""8"" width=""100%"" style=""border:none"">
	        {{EMAIL_BODY}}
            </table>
        </body>
        </html>";
    }
}