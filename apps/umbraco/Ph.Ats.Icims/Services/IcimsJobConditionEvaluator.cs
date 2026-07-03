using Ph.Ats.Icims.Config;

namespace Ph.Ats.Icims.Services
{
    /// <summary>
    /// Evaluates section-level <see cref="IcimsJobMetadataPredicate"/> rules against
    /// the resolved job's <c>JobAttributes</c> dictionary. Used by both the form builder
    /// (to decide which sections to surface) and the submission mapper (to reject fields
    /// whose section wasn't active for the job — defence against tampered submissions).
    /// </summary>
    public static class IcimsJobConditionEvaluator
    {
        /// <summary>
        /// Returns the set of FieldIds active for the given job attributes. A field is
        /// active when its owning section's predicates all evaluate true (or the
        /// section has no predicates).
        /// </summary>
        public static HashSet<string> ResolveActiveFieldIds(IcimsExtraFieldsConfig extras, IReadOnlyDictionary<string, string?> jobAttributes)
        {
            ArgumentNullException.ThrowIfNull(extras);
            jobAttributes ??= new Dictionary<string, string?>();

            var active = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var section in extras.Sections)
            {
                if (!Matches(section.Match, jobAttributes))
                {
                    continue;
                }

                foreach (var field in section.Fields)
                {
                    if (!string.IsNullOrWhiteSpace(field.FieldId))
                    {
                        active.Add(field.FieldId);
                    }
                }
            }

            return active;
        }

        /// <summary>
        /// Returns true when every predicate in <paramref name="predicates"/> evaluates
        /// true against <paramref name="attributes"/>. An empty predicate list matches
        /// everything (an "always active" section).
        /// </summary>
        public static bool Matches(IReadOnlyList<IcimsJobMetadataPredicate> predicates, IReadOnlyDictionary<string, string?> attributes)
        {
            if (predicates == null || predicates.Count == 0)
            {
                return true;
            }

            foreach (var predicate in predicates)
            {
                if (!EvaluatePredicate(predicate, attributes))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool EvaluatePredicate(IcimsJobMetadataPredicate predicate, IReadOnlyDictionary<string, string?> attributes)
        {
            if (string.IsNullOrWhiteSpace(predicate.Attribute))
            {
                return false;
            }

            attributes.TryGetValue(predicate.Attribute, out var actual);
            actual = actual?.Trim();

            return predicate.Operator?.ToLowerInvariant() switch
            {
                "equals" => string.Equals(actual, predicate.Value?.Trim(), StringComparison.OrdinalIgnoreCase),
                "notequals" => !string.Equals(actual, predicate.Value?.Trim(), StringComparison.OrdinalIgnoreCase),
                "in" => predicate.Values?.Any(v => string.Equals(v?.Trim(), actual, StringComparison.OrdinalIgnoreCase)) == true,
                "notin" => predicate.Values?.Any(v => string.Equals(v?.Trim(), actual, StringComparison.OrdinalIgnoreCase)) != true,
                "hasvalue" => !string.IsNullOrWhiteSpace(actual),
                _ => false
            };
        }
    }
}
