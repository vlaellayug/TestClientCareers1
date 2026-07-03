namespace Ph.Import.Core.Localization
{
    /// <summary>
    /// A lookup option with a stable filter value and optional localised display labels.
    /// Persisted by the import-time lookup generator and consumed by the read-time
    /// label resolver.
    /// </summary>
    public sealed class LocalizedLookupOption
    {
        /// <summary>Stable filter value sent to the search index (always the canonical, untranslated form).</summary>
        public string Value { get; set; } = string.Empty;

        /// <summary>Default display label (typically the same as <see cref="Value"/>).</summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Localised labels keyed by culture code (base language or region-specific).
        /// Resolution falls back exact culture → base language → <see cref="Label"/>.
        /// </summary>
        public Dictionary<string, string> Labels { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
