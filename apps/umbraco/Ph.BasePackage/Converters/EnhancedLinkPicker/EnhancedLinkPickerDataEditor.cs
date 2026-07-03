using Umbraco.Cms.Core.IO;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Services;

namespace Ph.BasePackage.Converters.EnhancedLinkPicker
{
    /// <summary>
    /// Server-side data editor for the Enhanced Link Picker. Replaces the previous
    /// manifest-only registration so the editor can resolve stored UDIs to node name
    /// and url for the back office (see <see cref="EnhancedLinkPickerValueEditor"/>),
    /// mirroring how Umbraco's Multi Url Picker resolves links in its value editor.
    /// </summary>
    [DataEditor(
        EnhancedLinkPickerConverter.EditorAlias,
        "Enhanced Link Picker",
        "~/App_Plugins/Ph.EnhancedLinkPicker/enhanced-link-picker.html",
        ValueType = ValueTypes.Json,
        Group = "pickers",
        Icon = "icon-link")]
    public class EnhancedLinkPickerDataEditor : DataEditor
    {
        private readonly IIOHelper _ioHelper;
        private readonly IEditorConfigurationParser _editorConfigurationParser;

        /// <summary>Initializes a new instance of the <see cref="EnhancedLinkPickerDataEditor"/> class.</summary>
        public EnhancedLinkPickerDataEditor(
            IDataValueEditorFactory dataValueEditorFactory,
            IIOHelper ioHelper,
            IEditorConfigurationParser editorConfigurationParser)
            : base(dataValueEditorFactory)
        {
            _ioHelper = ioHelper;
            _editorConfigurationParser = editorConfigurationParser;
        }

        /// <inheritdoc />
        protected override IConfigurationEditor CreateConfigurationEditor()
            => new EnhancedLinkPickerConfigurationEditor(_ioHelper, _editorConfigurationParser);

        /// <inheritdoc />
        protected override IDataValueEditor CreateValueEditor()
            => DataValueEditorFactory.Create<EnhancedLinkPickerValueEditor>(Attribute!);
    }
}
