using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Rest.Models.Report;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Service for getting Workday questionnaires
    /// </summary>
    public interface IQuestionnaireService
    {
        /// <summary>
        /// Gets a single questionnaire based on its WID
        /// </summary>
        /// <param name="id">the Workday ID (WID)</param>
        /// <returns>A questionnaire entry</returns>
        Task<QuestionnaireEntry?> GetQuestionnaireByIdAsync(string id, string? languageCode = null, bool useCache = true, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the custom RaaS report that contains questionnaire data
        /// </summary>
        /// <returns>A report</returns>
        Task<QuestionnairesReport> GetQuestionnairesReportAsync(string? languageCode = null, bool useCache = true, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets a questionnaire as nicely typed model
        /// </summary>
        /// <param name="id">the Workday ID (WID)</param>
        /// <returns>A questionnaire model</returns>
        Task<Questionnaire?> GetQuestionnaireFullByIdAsync(string id, string? languageCode = null, bool useCache = true, CancellationToken cancellationToken = default);
    }
}