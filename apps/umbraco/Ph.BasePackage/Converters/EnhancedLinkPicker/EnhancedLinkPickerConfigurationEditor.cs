using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;

namespace Ph.BasePackage.Converters.EnhancedLinkPicker
{
    /// <summary>
    /// Configuration editor for the <c>Ph.EnhancedLinkPicker</c> data editor.
    /// </summary>
    public class EnhancedLinkPickerConfigurationEditor : ConfigurationEditor<EnhancedLinkPickerConfiguration>
    {
        /// <summary>Initializes a new instance of the <see cref="EnhancedLinkPickerConfigurationEditor"/> class.</summary>
        public EnhancedLinkPickerConfigurationEditor(IIOHelper ioHelper, IEditorConfigurationParser editorConfigurationParser)
            : base(ioHelper, editorConfigurationParser)
        {
            // Default overlay size for new data type instances. (minNumber/maxNumber default to 0
            // via the int properties already.) Use the indexer, not Add: the base ConfigurationEditor
            // seeds keys from the [ConfigurationField] attributes, so Add would throw on a duplicate key.
            DefaultConfiguration["overlaySize"] = "small";
        }
    }
}
