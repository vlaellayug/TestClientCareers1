using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules
{
    [SwaggerSchema]
    public class PageSummary
    {
        private readonly StandardContentModelBase content;

        public PageSummary(StandardContentModelBase content)
        {
            this.content = content;
        }

        public Guid Id => this.content.Key;
        public string Name => this.content.Name;
        public IHtmlEncodedString? Heading => this.content.Heading;

        public IHtmlEncodedString? Summary => this.content.Summary != EmptyHtmlEncodedString.Value && this.content.Summary?.ToString() != "" ? this.content.Summary : new HtmlEncodedString(this.content.MastStrapline ?? "");

        public string Url => this.content.Url();

        [Crop(CropSize.Summary_592x395, CropDevice.Desktop, CropLayout.TwoColumn)]
        [Crop(CropSize.Summary_384x256, CropDevice.Desktop, CropLayout.ThreeColumn)]
        [Crop(CropSize.Summary_280x187, CropDevice.Desktop, CropLayout.FourColumn)]
        [Crop(CropSize.Summary_344x229, CropDevice.Mobile)]
        public MediaWithCrops? Image => this.content.Image;
    }
}
