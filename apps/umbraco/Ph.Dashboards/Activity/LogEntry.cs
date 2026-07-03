namespace Ph.Dashboards.Activity
{
    /// <summary>
    /// Represents a row of log activity
    /// </summary>
    public sealed class LogEntry
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public int NodeId { get; set; }

        public DateTime Datestamp { get; set; }

        public string LogHeader { get; set; } = string.Empty;

        public string Action => ActionMapper(this.LogHeader);

        public string LogComment { get; set; } = string.Empty;

        public string NodeName { get; set; } = string.Empty;

        public string UserName { get; set; } = string.Empty;

        public string UserEmail { get; set; } = string.Empty;

        public string? UserAvatar { get; set; }

        /// <summary>
        /// This maps the log header to a more friendly action verb
        /// </summary>
        /// <param name="header">The original header</param>
        /// <returns>The mapper header</returns>
        private static string ActionMapper(string header)
        {
            return header switch
            {
                "PublishVariant" => "Published",
                "Publish" => "Published",
                "New" => "Created",
                "Copy" => "Copied",
                "SaveVariant" => "Saved",
                "Save" => "Saved",
                "RollBack" => "Rolled Back",
                "Sort" => "Sorted",
                "Move" => "Moved",
                "Delete" => "Deleted",
                "Unpublish" => "Unpublished",
                "UnpublishVariant" => "Unpublished",
                _ => header,
            };
        }
    }
}
