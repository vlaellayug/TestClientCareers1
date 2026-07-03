using Ph.BasePackage.Core;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Settings
{
    /// <summary>
    /// Block Settings for personalisation checkbox
    /// </summary>
    public class PersonalisationCheckboxSettings : PublishedElementModel
    {
        public PersonalisationCheckboxSettings(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        ///<summary>
        /// Personalise?: Tick to personalise content to candidate
        ///</summary>
        public virtual bool Personalise => this.Value<bool>(PhConstants.Content.Personalise);
    }
}
