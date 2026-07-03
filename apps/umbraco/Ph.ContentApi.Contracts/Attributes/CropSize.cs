namespace Ph.ContentApi.Contracts.Attributes
{
    /// <summary>
    /// Enumerates the image crop sizes available in ImageCrops configuration.
    /// The name encodes the alias and dimensions as {Alias}_{Width}x{Height} — <see cref="CropAttribute"/> parses this at construction.
    /// Keep this enum in sync with the "ImageCrops:Crops" entries in appsettings.json.
    /// </summary>
    public enum CropSize
    {
        Mast_1440x800,
        Mast_1216x684,

        Wide_1216x516,
        Wide_343x146,

        Summary_592x395,
        Summary_384x256,
        Summary_344x229,
        Summary_280x187,

        Square_1440x1440,
        Square_576x576,
        Square_343x343,
        Square_184x184,
        Square_164x164,
        Square_96x96,
        Square_80x80,
        Square_56x56,
        Square_40x40,

        Portrait_576x658,
        Portrait_375x2000,
        Portrait_375x706,
        Portrait_343x392,

        Share_1200x630,
    }
}
