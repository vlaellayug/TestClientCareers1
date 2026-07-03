using Microsoft.AspNetCore.Http;
using Ph.BasePackage.Extensions;
using Ph.ContentApi.Contracts.Attributes;
using Schema.NET;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Blog
{
    /// <summary>
    /// Represents a blog post summary page
    /// </summary>
    public sealed class BlogAuthorSummary
    {
        private readonly BlogAuthor content;

        public BlogAuthorSummary(BlogAuthor content)
        {
            this.content = content;
        }

        public Guid Id => this.content.Key;

        public string? AuthorName => this.content.Name;

        public string Url => this.content.Url();

        public IHtmlEncodedString? Summary => this.content.Summary;

        [Crop(CropSize.Square_96x96, CropDevice.Desktop)]
        [Crop(CropSize.Square_80x80, CropDevice.Mobile)]
        public MediaWithCrops? Image => this.content.Image;

        public string? AuthorRole => this.content.Role;

        /// <summary>
        /// Converts to a schema.org Person
        /// </summary>
        /// <returns>https://schema.org/Person</returns>
        public Person ToPerson(HttpContext httpContext, string? culture = null)
        {
            var person = new Person()
            {
                Name = this.content.Name,
                Url = new Uri(this.content.Url(culture: culture, mode: UrlMode.Absolute)),
                Description = this.content.Summary?.ToString() ?? string.Empty,
            };

            if (this.Image != null && httpContext != null)
            {
                person.Image = this.Image.ToImageObject(httpContext) ?? new ImageObject();
            }

            return person;
        }
    }
}