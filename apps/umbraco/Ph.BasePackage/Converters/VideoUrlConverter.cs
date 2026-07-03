using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Ph.Video.Models;
using Ph.Video.Services;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;

namespace Ph.BasePackage.Converters
{
    /// <summary>
    /// Used to convert the results from the custom Video URL property editor into a strongly-typed model of <see cref="VideoResult"/>
    /// </summary>
    public class VideoUrlConverter : PropertyValueConverterBase
	{
		private readonly IVideoParserService _videoParserService;
		private readonly ILogger<VideoUrlConverter> _logger;

		public VideoUrlConverter(IVideoParserService videoParserService, ILogger<VideoUrlConverter> logger)
		{
			_videoParserService = videoParserService;
			_logger = logger;
		}

		public override bool IsConverter(IPublishedPropertyType propertyType) => propertyType.EditorAlias.InvariantEquals("Ph.VideoUrl");

		public override Type GetPropertyValueType(IPublishedPropertyType propertyType) => typeof(VideoResult);

		public override PropertyCacheLevel GetPropertyCacheLevel(IPublishedPropertyType propertyType) => PropertyCacheLevel.Element;

		public override object? ConvertSourceToIntermediate(IPublishedElement owner, IPublishedPropertyType propertyType, object? source, bool preview)
		{
			if (source == null)
			{
				return null;
			}

			var interString = source.ToString();

			if (interString != null && interString.DetectIsJson())
			{
				try
				{
					var videoResult = JsonConvert.DeserializeObject<VideoResult>(interString);
					return videoResult;
				}
				catch(Exception ex)
				{
					_logger.LogError(ex, "Can't deserialize {value} to VideoResult", interString);
				}
			}
			else if (!string.IsNullOrEmpty(interString))
			{
				// Support for older STRING values
				return _videoParserService.GetVideoDetails(interString);
			}

			return null;
		}

		public override object? ConvertIntermediateToObject(IPublishedElement owner, IPublishedPropertyType propertyType, PropertyCacheLevel referenceCacheLevel, object? inter, bool preview)
		{
			if (inter == null)
			{
				return null;
			}

			if (inter is VideoResult)
			{
				return inter;
			}

			return null;
		}
	}
}
