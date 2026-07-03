namespace Ph.BasePackage.Core
{
    /// <summary>
    /// Represents the data we need to store that reflects a candidate's application data
    /// </summary>
    public interface IApplyData
    {
        /// <summary>
        /// The ID of the application
        /// </summary>
        string ApplicationId { get; set; }

        /// <summary>
        /// The job reference of the job being applied for
        /// </summary>
        string JobReference { get; set; }

        /// <summary>
        /// The job ID of the job being applied for
        /// </summary>
        string JobId { get; set; }

        /// <summary>
        /// The job title of the job being applied for
        /// </summary>
        string JobTitle { get; set; }

        /// <summary>
        /// The candidate's first name
        /// </summary>
        string FirstName { get; set; }

        /// <summary>
        /// The candidate's last name
        /// </summary>
        string LastName { get; set; }

        /// <summary>
        /// Any optional message returned by the application system
        /// </summary>
        string? Message { get; set; }

        /// <summary>
        /// Any optional outcome returned by the application system
        /// </summary>
        string? Oucome { get; set; }

        /// <summary>
        /// Any optional reason for the application being rejected
        /// </summary>
        string? RejectionReason { get; set; }

        /// <summary>
        /// Gets whether the application was successful (or not)
        /// </summary>
        bool Success { get; set; }

        /// <summary>
        /// Gets any additional data you may wish to store
        /// </summary>
        public Dictionary<string, string>? AdditionalData { get; }
    }
}