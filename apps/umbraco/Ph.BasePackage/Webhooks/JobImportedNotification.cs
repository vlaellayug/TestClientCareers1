using Umbraco.Cms.Core.Notifications;

namespace Ph.BasePackage.Webhooks
{
    public class JobImportedNotification : INotification
    {
        /// <summary>
        /// List of IDs that were deleted during the import.
        /// </summary>
        public string[] DeletedIds { get; set; } = [];

        /// <summary>
        /// List of IDs that were updated during the import.
        /// </summary>
        public string[] UpdatedIds { get; set; } = [];

        /// <summary>
        /// List of IDs that were created during the import.
        /// </summary>
        public string[] NewIds { get; set; } = [];
    }
}
