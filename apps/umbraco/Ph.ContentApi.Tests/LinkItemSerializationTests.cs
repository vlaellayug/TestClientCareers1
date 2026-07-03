using System.Text.Json;
using FluentAssertions;
using Ph.ContentApi.Contracts.Models;

namespace Ph.ContentApi.Tests
{
    [TestClass]
    public class LinkItemSerializationTests
    {
        private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        [TestMethod]
        public void ButtonType_SerializesCamelCaseOnTheLink()
        {
            var item = new LinkItem { Title = "Apply", Target = "_self", ButtonType = "primary" };

            var json = JsonSerializer.Serialize(item, Options);

            json.Should().Contain("\"buttonType\":\"primary\"");
        }
    }
}
