using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Dashboards;

namespace Ph.ImageCrops.Composers
{
    /// <summary>
    /// Registers the Image Crops dashboard in the Media section
    /// </summary>
    [Weight(2)]
    public sealed class ImageCropsDashboard : IDashboard
    {
        public string Alias => "phDashboardImageCrops";

        public string[] Sections => new[]
        {
            Constants.Applications.Media
        };

        public string View => "/App_Plugins/Ph.Dashboard.ImageCrops/imagecrops.html";

        public IAccessRule[] AccessRules => Array.Empty<IAccessRule>();
    }
}
