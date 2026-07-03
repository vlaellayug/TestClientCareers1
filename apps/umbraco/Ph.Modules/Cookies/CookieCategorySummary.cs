using Ph.ContentApi.Contracts.Attributes;
using Ph.ContentApi.Contracts.Models;

namespace Ph.Modules.Cookies
{
    [SwaggerSchema]
    public class CookieCategorySummary
    {
        private readonly CookieCategory content;

        public CookieCategorySummary(CookieCategory content)
        {
            this.content = content;
        }

        public Guid Id => this.content.Key;
        public string Title => this.content.Title;

        public RichTextValue? Description => this.content.Description;
        public string Code => this.content.Code;
        public bool Necessary => this.content.IsNecessary;
    }
}
