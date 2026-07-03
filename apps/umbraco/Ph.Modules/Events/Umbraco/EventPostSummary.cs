using Ph.ContentApi.Contracts.Attributes;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Strings;

namespace Ph.Modules.Events.Umbraco
{
    [SwaggerSchema]
    public class EventPostSummary
    {
        private readonly EventPost content;

        public EventPostSummary(EventPost content)
        {
            this.content = content;
        }

        public Guid Id => content.Key;
        public IHtmlEncodedString? Heading => content.Heading;
        public string Name => content.Name;

        public IHtmlEncodedString? Summary => content.Summary;

        public string Url => content.Url();

        [Crop(CropSize.Summary_592x395, CropDevice.Desktop)]
        [Crop(CropSize.Summary_344x229, CropDevice.Mobile)]
        public MediaWithCrops? Image => content.Image;

        public string Location => content.Location;

        public DateTime StartDate => content.StartDate;

        public DateTime? EndDate => content.EndDate;

        public string? Time => content.Time;

        public string? AttendanceMode => content.FriendlyAttendanceMode;

        public string[] Categories => content.FriendlyCategories;

        public Link? ExternalLink => content.ExternalLink;
    }
}
