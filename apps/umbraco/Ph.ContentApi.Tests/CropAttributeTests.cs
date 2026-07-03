using FluentAssertions;
using Ph.ContentApi.Contracts.Attributes;

namespace Ph.ContentApi.Tests
{
    [TestClass]
    public class CropAttributeTests
    {
        [TestMethod]
        public void Constructor_ParsesEveryCropSizeIntoAliasAndDimensions()
        {
            foreach (CropSize size in Enum.GetValues<CropSize>())
            {
                var attr = new CropAttribute(size);

                attr.CropAlias.Should().NotBeNullOrWhiteSpace($"{size} should yield a non-empty alias");
                attr.Width.Should().BeGreaterThan(0, $"{size} should yield a positive width");
                attr.Height.Should().BeGreaterThan(0, $"{size} should yield a positive height");
            }
        }

        [TestMethod]
        public void Constructor_ParsesKnownValueCorrectly()
        {
            var attr = new CropAttribute(CropSize.Mast_1440x800);

            attr.CropAlias.Should().Be("Mast");
            attr.Width.Should().Be(1440);
            attr.Height.Should().Be(800);
            attr.Device.Should().Be(CropDevice.All);
            attr.Layout.Should().Be(CropLayout.None);
        }

        [TestMethod]
        public void Constructor_PreservesDeviceAndLayoutOverrides()
        {
            var attr = new CropAttribute(CropSize.Square_96x96, CropDevice.Mobile, CropLayout.TwoColumn);

            attr.Device.Should().Be(CropDevice.Mobile);
            attr.Layout.Should().Be(CropLayout.TwoColumn);
        }
    }
}
