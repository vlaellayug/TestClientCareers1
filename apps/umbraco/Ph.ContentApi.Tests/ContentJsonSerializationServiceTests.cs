using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using Ph.ContentApi.Processing;
using Ph.ContentApi.Processing.Processors;
using Ph.ContentApi.Services;
using Ph.Modules.Home;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;

namespace Ph.ContentApi.Tests
{
    /// <summary>
    /// Tests for ContentJsonSerializationService using real dependencies and content setup
    /// </summary>
    [TestClass]
    public class ContentJsonSerializationServiceTests
    {
        [TestMethod]
        public async Task PropertySerializationService_WithRealHomePage_SerializesCorrectly()
        {
            // Arrange - Create a real HomePage instance with properties matching your JSON
            var homePage = CreateHomePageWithProperties();
            var pipeline = new PropertySerializationPipeline(
            [
                new DefaultValueProcessor()
            ]);

            // Use real services instead of test implementations
            var mockLogger = new Mock<ILogger<PropertySerializationService>>();
            var mockHttpContextAccessor = new Mock<IHttpContextAccessor>();
            var propertyService = new PropertySerializationService(mockLogger.Object, mockHttpContextAccessor.Object);

            // Act - Test the real PropertySerializationService with the strongly-typed HomePage
            var properties = await propertyService.SerializePropertiesAsync(homePage, pipeline);

            // Assert - Validate that the real PropertySerializationService works correctly
            properties.Should().NotBeNull();
            properties.Should().NotBeEmpty();

            // Test that properties from your JSON structure are serialized with correct casing
            properties.Should().ContainKey("mastStrapline");
            properties["mastStrapline"].Should().Be("Join our visionaries, inventors & achievers, driving technology that will revolutionize the world.");

            properties.Should().ContainKey("mastVideoUrl");
            properties["mastVideoUrl"].Should().Be("https://video-cdn.happydance.love/blip/home-hero-video.mp4");

            // JsonIgnore properties should not be serialized
            properties.Should().NotContainKey("hasMastStrapline");
            properties.Should().NotContainKey("hasMastVideo");
        }

        [TestMethod]
        public async Task PropertySerializationService_CallsPopulateAsyncOnContentModels()
        {
            // Arrange - Create a mock BlogPost that we can verify PopulateAsync is called on
            var mockContent = CreateMockIPublishedContent();
            var mockValueFallback = new Mock<IPublishedValueFallback>();
            var blogPost = new Ph.Modules.Blog.BlogPost(mockContent.Object, mockValueFallback.Object);

            var pipeline = new PropertySerializationPipeline(new List<IValueProcessor>());
            var mockLogger = new Mock<ILogger<PropertySerializationService>>();
            var mockHttpContext = new Mock<IHttpContextAccessor>();
            var propertyService = new PropertySerializationService(mockLogger.Object, mockHttpContext.Object);

            // Act - Serialize properties which should call PopulateAsync
            var properties = await propertyService.SerializePropertiesAsync(blogPost, pipeline);

            // Assert - Verify that serialization completed without errors
            // Since BlogPost.PopulateAsync() currently just returns Task.CompletedTask,
            // we're testing that the reflection-based call doesn't throw exceptions
            properties.Should().NotBeNull();

            // Verify no error logs were generated for PopulateAsync calls
            mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Failed to populate content")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Never);
        }

        private HomePage CreateHomePageWithProperties()
        {
            // Create mock underlying IPublishedContent for the HomePage constructor
            var mockContent = CreateMockIPublishedContent();
            var mockValueFallback = new Mock<IPublishedValueFallback>();

            // Create the real HomePage instance
            var homePage = new HomePage(mockContent.Object, mockValueFallback.Object);

            // Set the properties to match your JSON data
            homePage.MastStrapline = "Join our visionaries, inventors & achievers, driving technology that will revolutionize the world.";
            homePage.MastVideoUrl = "https://video-cdn.happydance.love/blip/home-hero-video.mp4";

            // For this test, we'll test without the complex MediaWithCrops to focus on the core functionality
            // The PropertySerializationService should still serialize the properties we set

            return homePage;
        }

        private static Mock<IPublishedContent> CreateMockIPublishedContent()
        {
            var mockContent = new Mock<IPublishedContent>();
            var mockContentType = new Mock<IPublishedContentType>();

            // Setup basic content metadata
            mockContentType.Setup(x => x.Alias).Returns("home");
            mockContent.Setup(x => x.ContentType).Returns(mockContentType.Object);
            mockContent.Setup(x => x.Name).Returns("Home");
            mockContent.Setup(x => x.Key).Returns(Guid.Parse("4ca53f2a-268c-4c79-bf32-69902955b93e"));
            mockContent.Setup(x => x.CreateDate).Returns(DateTime.Parse("2022-06-30T12:23:21Z"));
            mockContent.Setup(x => x.UpdateDate).Returns(DateTime.Parse("2025-09-22T21:32:30.78Z"));

            // Setup properties based on your JSON data
            var properties = new Dictionary<string, IPublishedProperty>();

            // Image property
            var imageProperty = CreateImageProperty();
            properties.Add("image", imageProperty);

            // Boolean properties
            properties.Add("hasImage", CreateBooleanProperty("hasImage", true));
            properties.Add("hasMastStrapline", CreateBooleanProperty("hasMastStrapline", true));
            properties.Add("hasMastVideo", CreateBooleanProperty("hasMastVideo", true));
            properties.Add("hasBodyText", CreateBooleanProperty("hasBodyText", false));
            properties.Add("hasSummary", CreateBooleanProperty("hasSummary", false));
            properties.Add("hasContentBlocks", CreateBooleanProperty("hasContentBlocks", true));

            // String properties
            properties.Add("mastStrapline", CreateStringProperty("mastStrapline", "Join our visionaries, inventors & achievers, driving technology that will revolutionize the world."));
            properties.Add("mastVideoUrl", CreateStringProperty("mastVideoUrl", "https://video-cdn.happydance.love/blip/home-hero-video.mp4"));

            // Content blocks property
            properties.Add("contentBlocks", CreateContentBlocksProperty());

            mockContent.Setup(x => x.Properties).Returns(properties.Values);

            return mockContent;
        }

        private Mock<MediaWithCrops> CreateMockMediaWithCrops()
        {
            var mockMedia = new Mock<MediaWithCrops>();
            var mockContent = new Mock<IPublishedContent>();

            // Set up the mock media to match your JSON structure
            mockContent.Setup(x => x.Id).Returns(1304);
            mockContent.Setup(x => x.Name).Returns("Girl Holding Lights");

            mockMedia.Setup(x => x.Content).Returns(mockContent.Object);
            mockMedia.Setup(x => x.LocalCrops).Returns(new ImageCropperValue());

            return mockMedia;
        }

        private static IPublishedProperty CreateImageProperty()
        {
            var mockProperty = new Mock<IPublishedProperty>();
            mockProperty.Setup(x => x.Alias).Returns("image");
            mockProperty.Setup(x => x.HasValue(It.IsAny<string>(), It.IsAny<string>())).Returns(true);
            mockProperty.Setup(x => x.GetValue(It.IsAny<string>(), It.IsAny<string>())).Returns(new
            {
                id = 1304,
                name = "Girl Holding Lights",
                url = "/media/fyil2cyc/girl-holding-lights.jpg",
                mediaType = "Image",
                altText = "a woman holding a string of lights",
                width = 2000,
                height = 1414,
                crops = Array.Empty<object>()
            });
            return mockProperty.Object;
        }

        private static IPublishedProperty CreateBooleanProperty(string alias, bool value)
        {
            var mockProperty = new Mock<IPublishedProperty>();
            mockProperty.Setup(x => x.Alias).Returns(alias);
            mockProperty.Setup(x => x.HasValue(It.IsAny<string>(), It.IsAny<string>())).Returns(true);
            mockProperty.Setup(x => x.GetValue(It.IsAny<string>(), It.IsAny<string>())).Returns(value);
            return mockProperty.Object;
        }

        private static IPublishedProperty CreateStringProperty(string alias, string value)
        {
            var mockProperty = new Mock<IPublishedProperty>();
            mockProperty.Setup(x => x.Alias).Returns(alias);
            mockProperty.Setup(x => x.HasValue(It.IsAny<string>(), It.IsAny<string>())).Returns(true);
            mockProperty.Setup(x => x.GetValue(It.IsAny<string>(), It.IsAny<string>())).Returns(value);
            return mockProperty.Object;
        }

        private static IPublishedProperty CreateContentBlocksProperty()
        {
            var mockProperty = new Mock<IPublishedProperty>();
            mockProperty.Setup(x => x.Alias).Returns("contentBlocks");
            mockProperty.Setup(x => x.HasValue(It.IsAny<string>(), It.IsAny<string>())).Returns(true);
            mockProperty.Setup(x => x.GetValue(It.IsAny<string>(), It.IsAny<string>())).Returns(new
            {
                items = new[]
                {
                    new
                    {
                        content = new
                        {
                            contentType = "blockIntro",
                            id = "76c602f7-a0d8-42a4-84cc-f00aa0e358d4",
                            properties = new
                            {
                                alignCentre = true,
                                hasText = false,
                                hasLink = false,
                                heading = "Will our next great idea come from you? ",
                                hasHeading = true,
                                hasIntroText = true,
                                hasImage = false,
                                hasVideo = false,
                                hasIntroContent = true,
                                reverseLayout = false,
                                hideHeading = false,
                                anchorId = "",
                                hasAnchor = false
                            }
                        }
                    }
                }
            });
            return mockProperty.Object;
        }
    }

}
