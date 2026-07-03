using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;

namespace Ph.Video.Composers
{
    public sealed class VideoComposer : IComposer
    {
        public void Compose(IUmbracoBuilder builder)
        {
            builder.Services.Configure<VideoConfig>(builder.Config.GetSection("PhCreative:" + VideoConfig.ConfigSectionName));
        }
    }
}
