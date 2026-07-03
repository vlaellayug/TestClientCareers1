using Microsoft.Extensions.Options;
using Ph.Video;
using Ph.Video.Models;
using Ph.Video.Services;

namespace Ph.Tests.Video
{
    /// <summary>
    /// Tests for the <see cref="Ph.Video.Parsers"/>
    /// </summary>
    [TestClass]
    public class ParserTests
    {
        private static readonly IOptions<VideoConfig> defaultConfig = Options.Create(new VideoConfig());

        private static readonly IOptions<VideoConfig> privacyConfig = Options.Create(new VideoConfig() {  PrivacyMode = true });

        [TestMethod]
        [DataRow("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
        [DataRow("https://youtu.be/dQw4w9WgXcQ")]
        [DataRow("https://www.youtube.com/embed/dQw4w9WgXcQ")]
        [DataRow("https://www.youtube.com/watch?v=dQw4w9WgXcQ&otherparam=12&xyz=123")]
        [DataRow("https://www.youtube.com/shorts/dQw4w9WgXcQ")]
        [DataRow("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ")]
        public void YouTube_Parser(string url)
        {
            VideoParserService videoParserService = new(defaultConfig);

            VideoResult? video = videoParserService.GetVideoDetails(url);

            Assert.IsNotNull(video);

            Assert.AreEqual("YouTube", video.Parser);

            Assert.AreEqual("dQw4w9WgXcQ", video.VideoId);

            Assert.StartsWith("https://www.youtube.com/embed/dQw4w9WgXcQ", video.EmbedUrl);
        }

        [TestMethod]
        [DataRow("https://www.youtube.com/watch?v=dQw4w9WgXcQ")]
        [DataRow("https://youtu.be/dQw4w9WgXcQ")]
        [DataRow("https://www.youtube.com/embed/dQw4w9WgXcQ")]
        [DataRow("https://www.youtube.com/watch?v=dQw4w9WgXcQ&otherparam=12&xyz=123")]
        [DataRow("https://www.youtube.com/shorts/dQw4w9WgXcQ")]
        [DataRow("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ")]
        public void YouTube_Parser_PrivacyMode(string url)
        {
            VideoParserService videoParserService = new(privacyConfig);

            VideoResult? video = videoParserService.GetVideoDetails(url);

            Assert.IsNotNull(video);

            Assert.AreEqual("YouTube", video.Parser);

            Assert.AreEqual("dQw4w9WgXcQ", video.VideoId);

            Assert.StartsWith("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ", video.EmbedUrl);
        }

        [TestMethod]
        [DataRow("https://vimeo.com/172382998")]
        [DataRow("https://player.vimeo.com/video/172382998?h=ede736e0b6")]
        [DataRow("https://vimeo.com/172382998?embedded=true&source=vimeo_logo&owner=3504926")]
        public void Vimeo_Parser(string url)
        {
            VideoParserService videoParserService = new(defaultConfig);

            VideoResult? video = videoParserService.GetVideoDetails(url);

            Assert.IsNotNull(video);

            Assert.AreEqual("Vimeo", video.Parser);

            Assert.AreEqual("172382998", video.VideoId);

            Assert.IsTrue(video.EmbedUrl.Equals("https://player.vimeo.com/video/172382998"));
        }

        [TestMethod]
        [DataRow("https://vimeo.com/1022593845/7d1b4acba0")]
        [DataRow("https://vimeo.com/1022593845/7d1b4acba0?share=copy")]
        public void VimeoPrivate_Parser(string url)
        {
            VideoParserService videoParserService = new(defaultConfig);

            VideoResult? video = videoParserService.GetVideoDetails(url);

            Assert.IsNotNull(video);

            Assert.AreEqual("Vimeo", video.Parser);

            Assert.AreEqual("1022593845", video.VideoId);

            Assert.IsTrue(video.EmbedUrl.Equals("https://player.vimeo.com/video/1022593845?h=7d1b4acba0"));
        }

        [TestMethod]
        [DataRow("https://vimeo.com/172382998")]
        [DataRow("https://player.vimeo.com/video/172382998?h=ede736e0b6")]
        [DataRow("https://vimeo.com/172382998?embedded=true&source=vimeo_logo&owner=3504926")]
        public void Vimeo_Parser_PrivacyMode(string url)
        {
            VideoParserService videoParserService = new(privacyConfig);

            VideoResult? video = videoParserService.GetVideoDetails(url);

            Assert.IsNotNull(video);

            Assert.AreEqual("Vimeo", video.Parser);

            Assert.AreEqual("172382998", video.VideoId);

            Assert.IsTrue(video.EmbedUrl.Equals("https://player.vimeo.com/video/172382998?dnt=1"));
        }

        [TestMethod]
        [DataRow("https://players.brightcove.net/6022296330001/liMHqUwHx_default/index.html?videoId=6312884703112")]
        [DataRow("https://players.brightcove.net/1032292330019/index.html?videoId=6312884703112")]
        public void Brightcove_Parser(string url)
        {
            VideoParserService videoParserService = new(defaultConfig);

            VideoResult? video = videoParserService.GetVideoDetails(url);

            Assert.IsNotNull(video);

            Assert.AreEqual("Brightcove", video.Parser);

            Assert.AreEqual("6312884703112", video.VideoId);
        }

        [TestMethod]
        [DataRow("https://video.vidyard.com/watch/PaQzDAT1h8JqB8ivEu2j6Y")]
        [DataRow("https://video.vidyard.com/watch/PaQzDAT1h8JqB8ivEu2j6Y?")]
        [DataRow("https://video.vidyard.com/watch/PaQzDAT1h8JqB8ivEu2j6Y?autoplay=2&second=3.94")]
        public void Vidyard_Parser(string url)
        {
            VideoParserService videoParserService = new(defaultConfig);

            VideoResult? video = videoParserService.GetVideoDetails(url);

            Assert.IsNotNull(video);

            Assert.AreEqual("Vidyard", video.Parser);

            Assert.AreEqual("PaQzDAT1h8JqB8ivEu2j6Y", video.VideoId);
        }

		[TestMethod]
		[DataRow("https://platform.culturehq.com/story/7277")]
		[DataRow("https://platform.culturehq.com/story/7277?param1=test&param2=test")]
		[DataRow("https://platform.culturehq.com/video/7277")]
		public void CultureHQ_Parser(string url)
		{
			VideoParserService videoParserService = new(defaultConfig);

			VideoResult? video = videoParserService.GetVideoDetails(url);

			Assert.IsNotNull(video);

			Assert.AreEqual("CultureHQ", video.Parser);

			Assert.AreEqual("7277", video.VideoId);

            Assert.Contains("https://platform.culturehq.com/story", video.EmbedUrl);
		}
	}
}
