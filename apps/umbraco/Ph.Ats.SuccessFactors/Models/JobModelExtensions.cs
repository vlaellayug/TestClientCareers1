namespace Ph.Ats.SuccessFactors.Models
{
    public static class JobModelExtensions
    {
        /// <summary>
        /// Returns true when the requisition has at least one currently-active external posting.
        /// "Active external" = boardId "_external" + postingStatus in the live set
        /// + postEndDate either null or strictly after <paramref name="now"/>.
        /// Returns false when <see cref="JobRequisition.JobReqPostings"/> is null or empty —
        /// i.e. when postings weren't expanded, treat as not posted.
        /// </summary>
        public static bool HasActiveExternalPosting(this JobRequisition job, DateTime now)
        {
            var postings = job.JobReqPostings?.Results;
            if (postings == null || postings.Count == 0) return false;

            foreach (var posting in postings)
            {
                if (!string.Equals(posting.BoardId, PostingStatusValues.ExternalBoardId, StringComparison.OrdinalIgnoreCase)) continue;
                if (string.IsNullOrWhiteSpace(posting.PostingStatus) || !PostingStatusValues.LiveValues.Contains(posting.PostingStatus.Trim())) continue;
                if (posting.PostEndDate is { } endDate && endDate <= now) continue;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Helper to safely extract a value (Label, Code, or Id) from a filter navigation property.
        /// </summary>
        /// <param name="filter">The filter property (e.g. Filter3)</param>
        /// <param name="type">Which field to return (Label, ExternalCode, or Id)</param>
        /// <param name="locale">The locale code (only used if type is Label)</param>
        /// <returns>The string value or null</returns>
        public static string? GetFilterValue(this SapListWrapper<PicklistOption>? filter, PicklistValueType type, string locale = "en_US")
        {
            // 1. Safely extract the first option
            var option = filter?.Results?.FirstOrDefault();
            if (option == null) return null;

            // 2. Return the requested field
            return type switch
            {
                PicklistValueType.Id => option.Id,

                PicklistValueType.ExternalCode => option.ExternalCode,

                PicklistValueType.Label => GetLocalizedLabel(option, locale),

                _ => null
            };
        }

        private static string? GetLocalizedLabel(PicklistOption option, string locale)
        {
            if (option.PicklistLabels?.Results == null) return option.ExternalCode ?? option.Id;

            var labelObj = option.PicklistLabels.Results
                .FirstOrDefault(l => l.Locale != null && l.Locale.Equals(locale, StringComparison.OrdinalIgnoreCase))
                // Fallback to en_US default
                ?? option.PicklistLabels.Results.FirstOrDefault(l => l.Locale == "en_US");

            // Fallback chain: Localized Label -> ExternalCode -> Id
            return labelObj?.Label ?? option.ExternalCode ?? null;
        }
    }
}
