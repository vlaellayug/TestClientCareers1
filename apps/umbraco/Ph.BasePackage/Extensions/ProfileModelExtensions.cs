using Umbraco.Cms.Web.Website.Models;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// A set of extension methods for the ProfileModel class, which encapsulates a member taken from Umbraco.
    /// </summary>
    public static class ProfileModelExtensions
    {
        /// <summary>
        /// Checks whether a member represented by a profile model has a certain property, as indicated by the provided alias.
        /// Please note that unless the property is marked as editable by the member on Umbraco itself (on the member type) then the property will not available on this model,
        /// you'll need to look at grabbing an representation of the member in IPublishedContent or Member instead.
        /// </summary>
        /// <param name="model">
        /// The member as encapsulated by the profile model to check for a certain property.
        /// </param>
        /// <param name="alias">
        /// The alias of the property to check for on the ProfileModel.
        /// </param>
        /// <returns>
        /// Whether or not the member, as encapsulated by the ProfileModel has a property with the provided alias.
        /// </returns>
        public static bool HasProperty(this ProfileModel model, string alias)
        {
            return model.MemberProperties.Any(m => m.Alias == alias);
        }

        /// <summary>
        /// Checks whether a member represented by a profile model has certain property, which contains a value, as indicated by the provided alias.
        /// Please note that unless the property is marked as editable by the member on Umbraco itself (on the member type) then the property will not available on this model,
        /// you'll need to look at grabbing an representation of the member in IPublishedContent or Member instead.
        /// </summary>
        /// <param name="model">
        /// The member as encapsulated by the profile model to check for a certain property and it's value.
        /// </param>
        /// <param name="alias">
        /// The alias of the property to check for on the ProfileModel.
        /// </param>
        /// <returns>
        /// Whether or not the member, as encapsulated by the ProfileModel has a property (with an actual value!) with the provided alias.
        /// </returns>
        public static bool HasValue(this ProfileModel model, string alias)
        {
            return model.HasProperty(alias) && !string.IsNullOrWhiteSpace(model.MemberProperties.SingleOrDefault(m => m.Alias == alias)?.Value);
        }
    }
}