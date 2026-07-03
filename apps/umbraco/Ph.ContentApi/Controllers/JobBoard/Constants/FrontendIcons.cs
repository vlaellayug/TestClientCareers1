namespace Ph.ContentApi.Controllers.JobBoard.Constants
{
    /// <summary>
    /// Valid icon identifiers that are available in the frontend.
    /// These icon names correspond to React components exported from the frontend icon library.
    /// When configuring FieldDisplayConfig.Icon, use one of these constant values.
    /// </summary>
    /// <remarks>
    /// Source: C:\_Work\HD\Base\apps\frontend\src\ui\components\icons\index.ts
    /// Last updated: 2026-03-19
    /// </remarks>
    public static class FrontendIcons
    {
        #region Job-Related Icons
        /// <summary>
        /// Briefcase icon - typically used for job types, teams, or departments
        /// </summary>
        public const string Briefcase = "briefcase";

        /// <summary>
        /// Building icon - typically used for companies, organizations, or departments
        /// </summary>
        public const string Building = "building";

        /// <summary>
        /// Map pin icon - typically used for locations or addresses
        /// </summary>
        public const string MapPin = "map-pin";

        /// <summary>
        /// Clock icon - typically used for time-related information (posted date, duration, etc.)
        /// </summary>
        public const string Clock = "clock";
        #endregion

        #region General Navigation Icons
        /// <summary>
        /// Arrow block icon
        /// </summary>
        public const string ArrowBlock = "arrow-block";

        /// <summary>
        /// Arrow close icon
        /// </summary>
        public const string ArrowClose = "arrow-close";

        /// <summary>
        /// Arrow down icon
        /// </summary>
        public const string ArrowDown = "arrow-down";

        /// <summary>
        /// Arrow open icon
        /// </summary>
        public const string ArrowOpen = "arrow-open";

        /// <summary>
        /// Arrow left icon
        /// </summary>
        public const string ArrowLeft = "arrow-left";

        /// <summary>
        /// Arrow right icon
        /// </summary>
        public const string ArrowRight = "arrow-right";

        /// <summary>
        /// Back arrow icon
        /// </summary>
        public const string BackArrow = "back-arrow";

        /// <summary>
        /// Chevron down icon - typically used for dropdowns or expandable sections
        /// </summary>
        public const string ChevronDown = "chevron-down";
        #endregion

        #region Action Icons
        /// <summary>
        /// Close icon - typically used for closing modals, dialogs, or dismissing notifications
        /// </summary>
        public const string Close = "close";

        /// <summary>
        /// Menu icon - typically used for navigation menus or hamburger menus
        /// </summary>
        public const string Menu = "menu";

        /// <summary>
        /// Search icon - typically used for search inputs or search functionality
        /// </summary>
        public const string Search = "search";

        /// <summary>
        /// Filter icon - typically used for filtering options or filter controls
        /// </summary>
        public const string Filter = "filter";

        /// <summary>
        /// Save icon - typically used for save actions or indicating saved state
        /// </summary>
        public const string Save = "save";

        /// <summary>
        /// Saved icon - typically used to indicate an item has been saved
        /// </summary>
        public const string Saved = "saved";

        /// <summary>
        /// Bookmark icon - typically used for bookmarking or favoriting items
        /// </summary>
        public const string Bookmark = "bookmark";

        /// <summary>
        /// Share icon - typically used for sharing content or social sharing
        /// </summary>
        public const string Share = "share";

        /// <summary>
        /// Email icon - typically used for email-related actions or contact information
        /// </summary>
        public const string Email = "email";
        #endregion

        #region Media Icons
        /// <summary>
        /// Play icon - typically used for video or audio playback controls
        /// </summary>
        public const string Play = "play";

        /// <summary>
        /// Pause icon - typically used for video or audio pause controls
        /// </summary>
        public const string Pause = "pause";

        /// <summary>
        /// Message bubble icon - typically used for comments, messages, or chat
        /// </summary>
        public const string MessageBubble = "message-bubble";
        #endregion

        #region Aliases
        /// <summary>
        /// Location icon (alias for MapPin) - use for consistency with location-related fields
        /// </summary>
        public const string Location = "location";
        #endregion

        /// <summary>
        /// Gets all valid icon names as an array.
        /// Useful for validation or generating documentation.
        /// </summary>
        /// <returns>Array of all valid icon identifier strings</returns>
        public static string[] GetAllIcons()
        {
            return new[]
            {
                // Job-Related
                Briefcase,
                Building,
                MapPin,
                Clock,

                // General Navigation
                ArrowBlock,
                ArrowClose,
                ArrowDown,
                ArrowOpen,
                ArrowLeft,
                ArrowRight,
                BackArrow,
                ChevronDown,

                // Action Icons
                Close,
                Menu,
                Search,
                Filter,
                Save,
                Saved,
                Bookmark,
                Share,
                Email,

                // Media Icons
                Play,
                Pause,
                MessageBubble,

                // Aliases
                Location
            };
        }

        /// <summary>
        /// Checks if the provided icon name is valid.
        /// </summary>
        /// <param name="iconName">Icon name to validate</param>
        /// <returns>True if the icon name is valid, false otherwise</returns>
        public static bool IsValidIcon(string? iconName)
        {
            if (string.IsNullOrWhiteSpace(iconName))
                return false;

            return Array.Exists(GetAllIcons(), icon =>
                icon.Equals(iconName, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Gets recommended icons for common job-related fields.
        /// </summary>
        /// <param name="fieldName">Field name to get recommended icon for</param>
        /// <returns>Recommended icon identifier, or null if no recommendation</returns>
        public static string? GetRecommendedIconForField(string fieldName)
        {
            if (string.IsNullOrWhiteSpace(fieldName))
                return null;

            var field = fieldName.ToLowerInvariant();

            // Job-related fields
            if (field.Contains("team") || field.Contains("department") || field.Contains("category"))
                return Briefcase;

            if (field.Contains("location") || field.Contains("city") || field.Contains("region") || field.Contains("country"))
                return MapPin;

            if (field.Contains("date") || field.Contains("time") || field.Contains("posted") || field.Contains("published"))
                return Clock;

            if (field.Contains("company") || field.Contains("organization") || field.Contains("employer"))
                return Building;

            // Action-related fields
            if (field.Contains("email") || field.Contains("contact"))
                return Email;

            return null;
        }
    }
}
