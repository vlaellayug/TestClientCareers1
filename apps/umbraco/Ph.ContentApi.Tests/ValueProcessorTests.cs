using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Newtonsoft.Json;
using Ph.ContentApi.Contracts.Models;
using Ph.ContentApi.Processing;
using Ph.ContentApi.Processing.Processors;
using Ph.ContentApi.Services;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.Blocks;

namespace Ph.ContentApi.Tests
{
    /// <summary>
    /// Tests to verify that the PropertySerializationPipeline routes values to the correct processors.
    /// </summary>
    [TestClass]
    public class ValueProcessorTests
    {
        private PropertySerializationPipeline pipeline = null!;
        private Mock<IBlockSerializationService> mockBlockService = null!;
        private Mock<IPropertySerializationService> mockPropertySerializationService = null!;
        private Mock<ILogger<ContentPageProcessor>> mockLogger = null!;

        [TestInitialize]
        public void Setup()
        {
            // Setup mocks
            mockBlockService = new Mock<IBlockSerializationService>();
            mockPropertySerializationService = new Mock<IPropertySerializationService>();
            mockLogger = new Mock<ILogger<ContentPageProcessor>>();

            // Setup mock return values
            var mockApiElement = new Mock<ApiElement>();
            var mockApiBlockItem = new ApiBlockItem(mockApiElement.Object, null);
            var mockDictionary = new Dictionary<string, object?>();
            mockBlockService.Setup(x => x.SerializeBlockItemAsync(It.IsAny<BlockListItem>(), It.IsAny<IValueProcessorContext>()))
                .ReturnsAsync(mockApiBlockItem);

            mockPropertySerializationService.Setup(x => x.SerializeTypedBlockPropertiesAsync(It.IsAny<object>(), It.IsAny<IValueProcessorContext>()))
                .ReturnsAsync(mockDictionary);

            // Create all processors in priority order
            var processors = new List<IValueProcessor>
            {
                new BlockListValueProcessor(mockBlockService.Object),
                new ProjectTypeProcessor(),
                new TypedElementProcessor(mockPropertySerializationService.Object),
                //new MediaValueProcessor(),
                new ContentPageProcessor(mockPropertySerializationService.Object),
                new LinkValueProcessor(),
                new DefaultValueProcessor()
            };

            // Create the pipeline
            pipeline = new PropertySerializationPipeline(processors);
        }

        [TestMethod]
        public async Task ProcessValueAsync_String_UsesDefaultProcessor()
        {
            // Arrange
            var testValue = "Hello World";

            // Act
            var result = await pipeline.ProcessValueAsync(testValue);

            // Assert - DefaultProcessor returns the string as-is
            result.Should().Be("Hello World");
        }

        [TestMethod]
        public async Task ProcessValueAsync_Integer_UsesDefaultProcessor()
        {
            // Arrange
            var testValue = 42;

            // Act
            var result = await pipeline.ProcessValueAsync(testValue);

            // Assert - DefaultProcessor returns primitive values as-is
            result.Should().Be(42);
        }

        [TestMethod]
        public async Task ProcessValueAsync_ProjectAssemblyClass_UsesProjectTypeProcessor()
        {
            // Arrange - Use RichTextValue which is from Ph.Modules assembly
            var testValue = new RichTextValue { Markup = "<p>Test Content</p>" };

            // Act
            var result = await pipeline.ProcessValueAsync(testValue);

            // Assert - ProjectTypeProcessor returns a dictionary
            result.Should().NotBeNull();
            result.Should().BeOfType<Dictionary<string, object?>>();

            var dict = result as Dictionary<string, object?>;
            dict.Should().ContainKey("markup").WhoseValue.Should().Be("<p>Test Content</p>");
        }

        [TestMethod]
        public async Task ProcessValueAsync_NormalClass_UsesDefaultProcessor()
        {
            // Arrange
            var testValue = new TestNormalClass { Name = "Normal Item" };

            // Act
            var result = await pipeline.ProcessValueAsync(testValue);

            // Assert - Test assembly types also match the Ph.* rule and are handled by ProjectTypeProcessor
            result.Should().NotBeNull();
            result.Should().BeOfType<Dictionary<string, object?>>();

            var dict = result as Dictionary<string, object?>;
            dict.Should().ContainKey("name").WhoseValue.Should().Be("Normal Item");
        }

        [TestMethod]
        public async Task ProcessValueAsync_Link_UsesLinkProcessor()
        {
            // Arrange - Create actual Link instance
            var testLink = new Link
            {
                Name = "Test Link",
                Url = "https://example.com",
                Target = "_blank",
                Type = LinkType.External
            };

            // Act
            var result = await pipeline.ProcessValueAsync(testLink);

            // Assert - LinkValueProcessor returns a LinkItem
            result.Should().NotBeNull();
            result.Should().BeOfType<LinkItem>();

            var linkItem = result as LinkItem;
            linkItem.Should().NotBeNull();
            linkItem?.Title.Should().Be("Test Link");
            linkItem?.Target?.Should().Be("_blank");
        }

        [TestMethod]
        public async Task ProcessValueAsync_LinkCollection_ProcessesEachLink()
        {
            // Arrange - Create actual Link instances
            var testValue = new List<Link>
            {
                new Link { Name = "Link 1", Url = "https://example1.com", Type = LinkType.External },
                new Link { Name = "Link 2", Url = "https://example2.com", Type = LinkType.External }
            };

            // Act
            var result = await pipeline.ProcessValueAsync(testValue);

            // Assert - Should process each Link through LinkValueProcessor
            result.Should().NotBeNull();
            result.Should().BeOfType<List<object>>();

            var list = result as List<object>;
            list.Should().HaveCount(2);
            list.Should().AllBeOfType<LinkItem>();

            var linkItems = list?.Cast<LinkItem>().ToArray() ?? [];
            linkItems[0].Title.Should().Be("Link 1");
            linkItems[1].Title.Should().Be("Link 2");
        }

        [TestMethod]
        public async Task ProcessValueAsync_BlockListModel_UsesBlockListProcessor()
        {
            // Arrange - Try to create an empty BlockListModel from JSON
            var blockListJson = @"[]";
            var testBlockList = JsonConvert.DeserializeObject<BlockListModel>(blockListJson);

            testBlockList.Should().NotBeNull("Empty JSON array should deserialize to valid BlockListModel");

            // Act - Process the empty BlockListModel instance
            var result = await pipeline.ProcessValueAsync(testBlockList);

            // Assert - Should be processed by BlockListValueProcessor into an ApiBlockListModel
            result.Should().NotBeNull("BlockListModel should be processed, not ignored");
            result.Should().BeOfType<ApiBlockListModel>("BlockListModel should be processed into an ApiBlockListModel by BlockListValueProcessor");

            var apiBlockList = result as ApiBlockListModel;
            apiBlockList!.Items.Should().NotBeNull("Items collection should be present");
        }

        [TestMethod]
        public async Task ProcessValueAsync_Enum_UsesDefaultProcessor()
        {
            // Arrange
            var testValue = DayOfWeek.Monday;

            // Act
            var result = await pipeline.ProcessValueAsync(testValue);

            // Assert - DefaultProcessor converts enums to strings
            result.Should().Be("Monday");
        }

        [TestMethod]
        public async Task ProcessValueAsync_ProjectAssemblyEnum_ConvertsToString()
        {
            // Arrange - an enum from a Ph.* assembly. ProjectTypeProcessor must NOT claim it
            // (reflecting an enum as an object yields "{}"); it should fall through to the
            // DefaultValueProcessor and serialize as its string name.
            var testValue = TestProjectEnum.SecondValue;

            // Act
            var result = await pipeline.ProcessValueAsync(testValue);

            // Assert
            result.Should().Be("SecondValue");
        }

        [TestMethod]
        public async Task ProcessValueAsync_StringCollection_ProcessesEachString()
        {
            // Arrange
            var testValue = new List<string> { "First", "Second", "Third" };

            // Act
            var result = await pipeline.ProcessValueAsync(testValue);

            // Assert - Should process each string through DefaultProcessor
            result.Should().NotBeNull();
            result.Should().BeOfType<List<object>>();

            var list = result as List<object>;
            list.Should().HaveCount(3);
            list.Should().Contain("First");
            list.Should().Contain("Second");
            list.Should().Contain("Third");
        }

        [TestMethod]
        public async Task ProcessValueAsync_ProjectAssemblyClassCollection_ProcessesEachItem()
        {
            // Arrange
            var testValue = new List<RichTextValue>
            {
                new() { Markup = "<p>Item 1</p>" },
                new() { Markup = "<p>Item 2</p>" }
            };

            // Act
            var result = await pipeline.ProcessValueAsync(testValue);

            // Assert 
            // 1. Cast the main result safely
            var list = result.Should().BeOfType<List<object>>().Subject;
            list.Should().HaveCount(2);

            // 2. Cast and verify the first item
            var firstItem = list[0].Should().BeOfType<Dictionary<string, object?>>().Subject;
            firstItem.Should().ContainKey("markup").WhoseValue.Should().Be("<p>Item 1</p>");

            // 3. Cast and verify the second item
            var secondItem = list[1].Should().BeOfType<Dictionary<string, object?>>().Subject;
            secondItem.Should().ContainKey("markup").WhoseValue.Should().Be("<p>Item 2</p>");
        }

        [TestMethod]
        public async Task ProcessValueAsync_EmptyCollection_ReturnsEmptyList()
        {
            // Arrange
            var testValue = new List<string>();

            // Act
            var result = await pipeline.ProcessValueAsync(testValue);

            // Assert
            result.Should().NotBeNull();
            result.Should().BeOfType<List<object>>();

            var list = result as List<object>;
            list.Should().BeEmpty();
        }

        [TestMethod]
        public async Task ProcessValueAsync_MixedTypeCollection_ProcessesEachCorrectly()
        {
            // Arrange - Note: In reality this wouldn't happen due to typing, but tests the concept
            var testValue = new List<object> { "String Value", 42, DayOfWeek.Friday };

            // Act
            var result = await pipeline.ProcessValueAsync(testValue);

            // Assert - Each item should be processed by DefaultProcessor
            result.Should().NotBeNull();
            result.Should().BeOfType<List<object>>();

            var list = result as List<object>;
            list.Should().HaveCount(3);
            list.Should().Contain("String Value");  // String as-is
            list.Should().Contain(42);              // Int as-is
            list.Should().Contain("Friday");        // Enum to string
        }
    }

    // Test class for non-project assembly testing (stays in test assembly, won't be processed by ProjectTypeProcessor)
    public class TestNormalClass
    {
        public string Name { get; set; } = "Normal";
    }

    // Enum in a Ph.* (test) assembly used to verify enums fall through to DefaultValueProcessor.
    public enum TestProjectEnum
    {
        FirstValue,
        SecondValue
    }
}
