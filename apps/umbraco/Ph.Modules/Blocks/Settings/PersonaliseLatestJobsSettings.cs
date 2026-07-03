using Ph.BasePackage.Core;
using Ph.ContentApi.Contracts.Extensions;
using Ph.ContentApi.Contracts.Models;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Blocks.Settings
{
    /// <summary>
    /// Block personalisation settings for Latest Jobs block
    /// </summary>
    public class PersonaliseLatestJobsSettings : PublishedElementModel
    {
        public PersonaliseLatestJobsSettings(IPublishedElement content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        ///<summary>
        /// Personalise?: Tick to personalise jobs to candidate
        ///</summary>
        public virtual bool Personalise => this.Value<bool>(PhConstants.Content.Personalise);

        ///<summary>
        /// Personalised Heading: The heading shown when personalisation is enabled
        ///</summary>
        public virtual string? PersonalisedHeading => this.Value<string>("personalisedHeading");

        ///<summary>
        /// Personalised Intro: The intro text shown when personalisation is enabled
        ///</summary>
        public virtual RichTextValue? PersonalisedIntro => this.GetRichText("personalisedIntro");
    }
}
