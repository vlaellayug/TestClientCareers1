using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Blog
{
    /// <summary>
    /// Represents a blog post summary page
    /// </summary>
    [SwaggerSchema]
    public sealed class BlogPostSummary
    {
        private readonly BlogPost content;

        public BlogPostSummary(BlogPost content)
        {
            this.content = content;
        }

        public Guid Id => this.content.Key;
        public IHtmlEncodedString? Heading => this.content.Heading;

        public IHtmlEncodedString? Summary => this.content.Summary;

        public string Url => this.content.Url();


        /// <summary>
        /// Get the display date of this blog post
        /// </summary>
        public DateTime DisplayDate => this.content.DisplayDate;

        [Crop(CropSize.Summary_592x395, CropDevice.Desktop, CropLayout.TwoColumn)]
        [Crop(CropSize.Summary_384x256, CropDevice.Desktop, CropLayout.ThreeColumn)]
        [Crop(CropSize.Summary_280x187, CropDevice.Desktop, CropLayout.FourColumn)]
        [Crop(CropSize.Summary_344x229, CropDevice.Mobile)]
        [Crop(CropSize.Mast_1216x684, CropDevice.Mobile)] // Used in the feature image
        public MediaWithCrops? Image => this.content.Image;

        public string CategoryName => this.content.CategoryName;

        public string CategoryUrl => this.content.CategoryUrl;

        public IEnumerable<string>? Tags => this.content.Tags;

        public IEnumerable<BlogAuthorSummary>? Authors => this.content.Authors;
    }
}