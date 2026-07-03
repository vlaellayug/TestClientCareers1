namespace Ph.ContentApi.Contracts.Attributes
{
    /// <summary>
    /// Identifies which viewport a crop is intended for, so frontends can pick the right size per device.
    /// </summary>
    public enum CropDevice
    {
        All,
        Desktop,
        Mobile,
    }
}
