using Umbraco.Cms.Core.Dictionary;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Small shared helper base for application form builders.
    /// </summary>
    public abstract class ApplicationFormBuilderBase
    {
        private readonly ICultureDictionaryFactory cultureDictionaryFactory;

        protected ApplicationFormBuilderBase(ICultureDictionaryFactory cultureDictionaryFactory)
        {
            this.cultureDictionaryFactory = cultureDictionaryFactory ?? throw new ArgumentNullException(nameof(cultureDictionaryFactory));
        }

        /// <summary>
        /// Gets the default regex pattern used for generic phone-number fields.
        /// </summary>
        protected virtual string DefaultPhonePattern => @"^[0-9+\s().-]{5,20}$";

        /// <summary>
        /// Resolves a localized dictionary value with a fallback when no dictionary entry exists.
        /// </summary>
        protected string GetLocalizedText(string key, string fallback)
        {
            var dictionary = cultureDictionaryFactory.CreateDictionary();
            var value = dictionary[key];

            return string.IsNullOrWhiteSpace(value) || value.Equals(key, StringComparison.Ordinal)
                ? fallback
                : value;
        }

    }
}
