using Ph.Ats.WorkdayDirect.Rest.Models.Report;
using Ph.BasePackage.Core;

namespace Ph.Ats.WorkdayDirect.Models
{
    /// <summary>
    /// Represents a job in Workday.
    /// </summary>
    public sealed class WorkdayJob : INewContent
    {
        /// <summary>
        /// Gets the WID of the job (Workday ID GUID).
        /// </summary>
        public required string Id { get; set; }

        /// <summary>
        /// Gets the job reference eg. R-001115
        /// </summary>
        public required string Reference { get; set; }

        /// <summary>
        /// Gets the job title.
        /// </summary>
        public required string Title { get; set; }

        /// <summary>
        /// Gets the status of the job requisition.
        /// </summary>
        public required WorkdayField Status { get; set; }

        /// <summary>
        /// Gets the language code, when set (this comes from the API client making the request)
        /// </summary>
        public string? LanguageCode { get; set; }

        /// <summary>
        /// Gets the main job description.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Gets any additional description for the job.
        /// </summary>
        public string? AdditionalDescription { get; set; }

        /// <summary>
        /// Gets a summary of the job, if provided
        /// </summary>
        public string? Summary { get; set; }

        public bool AvailableForRecruiting { get; set; }

        /// <summary>
        /// Indicates the job is a confidential requisition
        /// </summary>
        public bool ConfidentialRequisition { get; set; }

        /// <summary>
        /// Gets a reference to the job application template (not really used)
        /// </summary>
        public WorkdayField? JobApplicationTemplate { get; set; }

        /// <summary>
        /// Gets the the earliest date a candidate is able to be hired.
        /// </summary>
        public DateTime? StartDate { get; set; }

        /// <summary>
        /// Gets the target hire date for the job requisition.
        /// </summary>
        public DateTime? TargetHireDate { get; set; }

        /// <summary>
        /// Gets the job profile reference
        /// </summary>
        public WorkdayField? JobProfile { get; set; }

        /// <summary>
        /// Gets the worker type eg. Employee, Contractor, etc.
        /// </summary>
        public WorkdayField? WorkerType { get; set; }

        /// <summary>
        /// Gets the remote type reference
        /// </summary>
        public WorkdayField? RemoteType { get; set; }

        /// <summary>
        /// Gets the prary location for the job
        /// </summary>
        public WorkdayField? PrimaryLocation { get; set; }

        /// <summary>
        /// Gets the additional locations for the job.
        /// </summary>
        public List<WorkdayField> AdditionalLocations { get; set; } = [];

        /// <summary>
        /// Gets the time type for the job, such as Full-Time, Part-Time, etc.
        /// </summary>
        public WorkdayField? TimeType { get; set; }

        /// <summary>
        /// Gets the contract type for the job, such as Permanent, Temporary, etc.
        /// </summary>
        public WorkdayField? ContractType { get; set; }

        /// <summary>
        /// Gets the employee type for the job, such as Regular, Temporary, Fixed Term, etc.
        /// Sourced from the job posting's Job_Type_Reference (Employee_Type_ID).
        /// </summary>
        public WorkdayField? EmployeeType { get; set; }

        /// <summary>
        /// Gets or sets the scheduled weekly hours for the job.
        /// This is nullable as not all job postings may specify a fixed number of hours,
        /// or the role might be flexible/part-time without a precise weekly commitment defined.
        /// </summary>
        public int? ScheduledWeeklyHours { get; set; }

        /// <summary>
        /// Gets or sets a reference to the specific shift associated with this job in Workday.
        /// This is nullable because not all jobs operate on a defined shift schedule,
        /// or the shift information might not be explicitly provided for all roles.
        /// </summary>
        public WorkdayField? ShiftReference { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether this job should be highlighted or given special prominence.
        /// This flag is typically used for marketing or increased visibility on job boards.
        /// </summary>
        public bool SpotlightJob { get; set; }

        /// <summary>
        /// Gets or sets a reference to the specific position definition in Workday.
        /// This is a crucial identifier for the unique job opening within the Workday system.
        /// It is nullable to accommodate scenarios where the position reference might be
        /// temporarily unavailable or optional in certain data exports.
        /// </summary>
        public WorkdayField? PositionReference { get; set; }

        /// <summary>
        /// Gets or sets a reference to the primary questionnaire intended for internal applicants.
        /// This is nullable as not all job applications require a specific questionnaire for internal candidates,
        /// or it might be optional based on the role's requirements.
        /// </summary>
        public WorkdayField? InternalQuestionnaireReference { get; set; }

        /// <summary>
        /// Gets or sets a reference to a secondary questionnaire for internal applicants.
        /// This is used when additional screening or information is required beyond the primary questionnaire,
        /// and is nullable as it's not always present or needed.
        /// </summary>
        public WorkdayField? InternalSecondaryQuestionnaireReference { get; set; }

        /// <summary>
        /// Gets or sets a reference to the primary questionnaire intended for external applicants.
        /// This is nullable as not all job applications require a specific questionnaire for external candidates,
        /// or it might be optional based on the role's requirements.
        /// </summary>
        public WorkdayField? ExternalQuestionnaireReference { get; set; }

        /// <summary>
        /// Gets or sets a reference to a secondary questionnaire for external applicants.
        /// This is used when additional screening or information is required beyond the primary questionnaire,
        /// and is nullable as it's not always present or needed.
        /// </summary>
        public WorkdayField? ExternalSecondaryQuestionnaireReference { get; set; }

        /// <summary>
        /// Gets or sets a reference to the supervisory organization responsible for this job.
        /// This helps define the reporting structure and team context within the organization.
        /// It is nullable as the supervisory organization might not always be explicitly
        /// defined or available in all job data extracts.
        /// </summary>
        public WorkdayField? SupervisoryOrgReference { get; set; }

        /// <summary>
        /// Gets the company assignment reference from requisition organization data, if present.
        /// </summary>
        public WorkdayField? CompanyAssignmentReference { get; set; }

        /// <summary>
        /// Gets the cost center assignment reference from requisition organization data, if present.
        /// </summary>
        public WorkdayField? CostCenterAssignmentReference { get; set; }

        /// <summary>
        /// Gets the business unit assignment reference from requisition organization data, if present.
        /// </summary>
        public WorkdayField? BusinessUnitAssignmentReference { get; set; }

        /// <summary>
        /// Gets the base pay reference for the job, if any.
        /// </summary>
        public WorkdayPayPlan? PayPlan { get; set; }

        /// <summary>
        /// Gets the job family group reference for this job, if any.
        /// </summary>
        public WorkdayJobFamilyGroup? JobFamilyGroup { get; set; }

        /// <summary>
        /// Gets the job family reference for this job, if any.
        /// </summary>
        public WorkdayJobFamily? JobFamily { get; set; }

        /// <summary>
        /// Gets whether this is an evergreen job requisition
        /// </summary>
        public bool Evergreen { get; set; }

        #region Enhanced Fields

        // These fields are not part of the Workday API, but are added to enhance the job model we return.

        /// <summary>
        /// Gets the full locations for the job (primary first)
        /// </summary>
        public List<WorkdayLocation> Locations { get; } = [];

        /// <summary>
        /// Gets the URL of the job on Workday website
        /// </summary>
        public string? ExternalUrl { get; set; }

        /// <summary>
        /// Gets the application URL for the job on Workday website
        /// </summary>
        public string? ApplicationUrl { get; set; }

        /// <summary>
        /// Gets the main external questionnaire entry for this job, if any.
        /// </summary>
        public QuestionnaireEntry? ExternalQuestionnaireEntry { get; set; }

        /// <summary>
        /// Gets the secondary external questionnaire entry for this job, if any.
        /// </summary>
        public QuestionnaireEntry? ExternalSecondaryQuestionnaireEntry { get; set; }

        /// <summary>
        /// Gets the main reference eg. R-001115
        /// </summary>
        public string Identifier => this.Reference;

        public bool IsDeleted => false;

        #endregion Enhanced Fields

        public override string ToString() => $"{Reference}: {Title} [{LanguageCode}]";
    }
}
