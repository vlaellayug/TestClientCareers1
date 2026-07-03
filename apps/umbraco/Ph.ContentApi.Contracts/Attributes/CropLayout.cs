namespace Ph.ContentApi.Contracts.Attributes
{
    /// <summary>
    /// Identifies which multi-column layout a crop targets, so frontends can pick the right size per column count.
    /// Use <see cref="None"/> when the crop is not column-count dependent.
    /// </summary>
    public enum CropLayout
    {
        None,
        TwoColumn,
        ThreeColumn,
        FourColumn,
    }
}
