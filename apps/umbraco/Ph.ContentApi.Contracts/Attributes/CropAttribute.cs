using System.Globalization;

namespace Ph.ContentApi.Contracts.Attributes
{
    /// <summary>
    /// Restricts which image crops are returned for a <see cref="Umbraco.Cms.Core.Models.MediaWithCrops"/> property.
    /// Stack multiple attributes to request several sizes. When no attributes are present, all configured crops are returned.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = true)]
    public sealed class CropAttribute : Attribute
    {
        public CropAttribute(CropSize size, CropDevice device = CropDevice.All, CropLayout layout = CropLayout.None)
        {
            var name = size.ToString();
            var underscore = name.IndexOf('_');
            var dims = underscore > 0 ? name[(underscore + 1)..].Split('x') : [];

            if (underscore <= 0
                || dims.Length != 2
                || !int.TryParse(dims[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var width)
                || !int.TryParse(dims[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var height))
            {
                throw new ArgumentException(
                    $"CropSize '{name}' must follow the {{Alias}}_{{Width}}x{{Height}} format.", nameof(size));
            }

            CropAlias = name[..underscore];
            Width = width;
            Height = height;
            Device = device;
            Layout = layout;
        }

        public string CropAlias { get; }

        public int Width { get; }

        public int Height { get; }

        public CropDevice Device { get; }

        public CropLayout Layout { get; }
    }
}
