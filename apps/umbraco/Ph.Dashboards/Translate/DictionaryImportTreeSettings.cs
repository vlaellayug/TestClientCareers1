namespace Ph.Dashboards.Translate
{
    /// <summary>
    /// Settings for the dictionary CSV import tree, which lives under the built-in Translation section.
    /// </summary>
    public sealed class DictionaryImportTreeSettings
    {
        /// <summary>
        /// The built-in Translation section alias the tree attaches to.
        /// </summary>
        public const string SectionAlias = "translation";

        /// <summary>
        /// The tree alias. Also the convention folder Umbraco uses to resolve the view:
        /// /App_Plugins/{PluginAreaName}/backoffice/{TreeAlias}/{method}.html
        /// </summary>
        public const string TreeAlias = "phDictionaryImport";

        /// <summary>
        /// The MVC plugin area name for the tree controller.
        /// </summary>
        public const string PluginAreaName = "PhDictionaryImport";

        /// <summary>
        /// The view method/template name (resolves to import.html).
        /// </summary>
        public const string ImportMethod = "import";

        /// <summary>
        /// The display title for the tree.
        /// </summary>
        public const string TreeTitle = "Dictionary Import";
    }
}
