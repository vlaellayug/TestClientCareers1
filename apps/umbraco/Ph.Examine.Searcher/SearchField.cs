using System.Globalization;

namespace Ph.Examine.Searcher
{
    /// <summary>
    /// Represents a field in the Examine index that will be searched.
    /// </summary>
    public sealed class SearchField : ISearchField
    {
        /// <summary>
        /// Instantiate the examine search field
        /// </summary>
        /// <param name="fieldName">The name of the field</param>
        /// <param name="boost">The optional boost value - this should be a positive number. Higher numbers will boost the field more.</param>
        /// <param name="fuzziness">The optional 'fuzziness' for matching this field. This should be between 0 and 1; with a value closer to 1 only terms with a higher similarity will be matched.</param>
        /// <param name="invariant">Set to true if you wish this field to be searched as invariant, even if a culture is passed in</param>
        public SearchField(string fieldName, float? boost = null, float? fuzziness = null, bool invariant = false)
        {
            if (string.IsNullOrEmpty(fieldName))
            {
                throw new ArgumentNullException((fieldName), "The field name you set was either null or empty - it should be the name of a field in the Examine index.");
            }

            if (boost.HasValue && boost.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(boost), $"The boost value for the field {fieldName}  must be a positive number - you passed in {boost.Value}");
            }

            if (fuzziness.HasValue && (fuzziness.Value <= 0 || fuzziness.Value > 1))
            {
                throw new ArgumentOutOfRangeException(nameof(fuzziness), $"The fuzziness value for the field {fieldName} should be between 0 and 1 (not inclusive) - you passed in {fuzziness.Value}");
            }

            this.Name = fieldName.Trim();
            this.Boost = boost;
            this.Fuzziness = fuzziness;
            this.Invariant = invariant;
        }

        /// <summary>
        /// Gets the field name to be searched in the Examine index
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// Gets the optional boost value applied. Higher values boost the score of matches against this field.
        /// </summary>
        public float? Boost { get; private set; }

        /// <summary>
        /// Gets the optional "fuzziness" of how matches should be applied when searching this field. The higher the number, the more similar the match must be, with lower numbers making matching more fuzzy.
        /// </summary>
        public float? Fuzziness { get; private set; }

        /// <summary>
        /// Gets whether to force this field to be searched as an invariant field (without culture) even when a culture is set. Default is false.
        /// </summary>
        public bool Invariant { get; private set; }

        /// <summary>
        /// Gets the term modifiers (ie. boost and fuzzines) as a Lucene formatted raw query string
        /// </summary>
        public string ToTermModifier()
        {
            return string.Format(CultureInfo.InvariantCulture, "{0}{1}", this.Boost.HasValue ? "^" + this.Boost.Value.ToString(CultureInfo.InvariantCulture) : string.Empty, this.Fuzziness.HasValue ? "~" + this.Fuzziness.Value.ToString(CultureInfo.InvariantCulture) : string.Empty);
        }

        /// <summary>
        /// Gets a string representation of the field name
        /// </summary>
        public override string ToString()
        {
            return this.Name ?? string.Empty;
        }
    }
}