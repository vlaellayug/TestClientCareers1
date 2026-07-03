using Ph.BasePackage.Extensions;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.Modules.Extensions
{
    /// <summary>
    /// Extension methods for content models
    /// </summary>
    public static class ContentExtensions
    {
        /// <summary>
        /// Returns the heading, broken down into segments
        /// </summary>
        /// <param name="model">The content model with the heading</param>
        /// <returns>A list of the individual segments of the heading</returns>
        public static HashSet<string> NameSegments(this StandardContentModelBase model)
        {
            if (model == null || model.Heading == null) return [];

            return model.Heading.StripTags().SplitIntoDistinctSegments();
        }

        /// <summary>
        /// Gets the site settings
        /// </summary>
        /// <param name="content">The current published content</param>
        /// <returns>The current site settings</returns>
        public static SiteSettings SiteSettings(this IPublishedContent content)
        {
            return content.HomePage().FirstChild<SiteSettings>() ?? throw new InvalidOperationException("No Site Settings found - please ensure they are created");
        }

        /// <summary>
        /// Orders a list of models of <see cref="StandardContentModelBase"/> using the <see cref="PersonalisationData"/> fetched from any personalisation data service
        /// </summary>
        /// <typeparam name="T">The type of the model to order by</typeparam>
        /// <param name="list">The list of items to order</param>
        /// <param name="personalisationData">The personalisation data to use to determine the ordering</param>
        /// <param name="thenBy">An optional function to further sub-order the personalised results using a "then by descending" query</param>
        /// <param name="personalisationEnabled">A flag indicating whether personalisation is enabled or not</param>
        /// <param name="defaultOrderBy">An optional function to order by descending the original list if there's no personalisation data to apply</param>
        /// <returns>A structure that contains the list and whether any personalisation was performed</returns>
        public static PersonalisedList<T> OrderByPersonalised<T>(this IEnumerable<T> list, PersonalisationData personalisationData, bool personalisationEnabled, Func<KeyValuePair<T, int>, object>? thenBy = null, Func<T, object>? defaultOrderBy = null) where T : StandardContentModelBase
        {
            var personalisedList = new PersonalisedList<T>();

            if (list == null)
            {
                personalisedList.Listing = new List<T>(0);
                return personalisedList;
            }

            if (!personalisationEnabled || personalisationData == null || (personalisationData.ViewedLocationIds.IsEmpty && personalisationData.ViewedTeamIds.IsEmpty))
            {
                if (defaultOrderBy != null)
                {
                    list = list.OrderByDescending(defaultOrderBy);
                }

                personalisedList.Listing = list.ToList();

                return personalisedList;
            }

            var ranked = new Dictionary<T, int>(list.Count());
            bool hasBeenPersonalised = false;

            foreach (var listItem in list)
            {
                int total = 0;

                foreach (var loc in listItem.PersonalisedData.LocationIds)
                {
                    if (personalisationData.ViewedLocationIds.TryGetValue(loc, out int count))
                    {
                        total += count;
                        hasBeenPersonalised = true;
                    }
                }

                foreach (var team in listItem.PersonalisedData.TeamIds)
                {
                    if (personalisationData.ViewedTeamIds.TryGetValue(team, out int count))
                    {
                        total += count;
                        hasBeenPersonalised = true;
                    }
                }

                ranked.Add(listItem, total);
            }

            personalisedList.IsPersonalised = hasBeenPersonalised;

            if (hasBeenPersonalised)
            {
                var query = ranked.OrderByDescending(x => x.Value);

                if (thenBy != null)
                {
                    query = query.ThenByDescending(thenBy);
                }

                personalisedList.Listing = query.Select(x => x.Key).Cast<T>().ToList();
            }
            else
            {
                if (defaultOrderBy != null)
                {
                    list = list.OrderByDescending(defaultOrderBy);
                }

                personalisedList.Listing = list.ToList();
            }

            return personalisedList;
        }
    }
}