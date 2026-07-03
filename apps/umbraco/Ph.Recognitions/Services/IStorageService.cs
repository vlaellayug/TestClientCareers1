using Ph.Recognitions.Models;
using Ph.Recognitions.Models.Dashboard;

namespace Ph.Recognitions.Services
{
    /// <summary>
    /// Service for persisting recognitions in a database
    /// </summary>
    public interface IStorageService
    {
        /// <summary>
        /// Inserts a new recognition record into the database.
        /// </summary>
        /// <param name="recognition">The recognition object containing the data to be saved.</param>
        /// <returns>The created <see cref="Recognition"/> object with the database-generated ID.</returns>
        Recognition CreateRecognition(Recognition recognition);

        /// <summary>
        /// Deletes a recognition record from the database by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the recognition to be deleted.</param>
        /// <returns>The number of records deleted. Returns 1 if the record was successfully deleted, otherwise 0.</returns>
        int DeleteRecognition(int id);

        /// <summary>
        /// Retrieves a specific recognition record by its unique identifier.
        /// </summary>
        /// <typeparam name="T">The type of recognition to retrieve, which must inherit from <see cref="Recognition"/>.</typeparam>
        /// <param name="id">The unique identifier of the recognition.</param>
        /// <returns>The <see cref="Recognition"/> object if found, or null if no matching record is found.</returns>
        T? GetRecognition<T>(int id) where T : Recognition;

        /// <summary>
        /// Updates an existing recognition record in the database.
        /// </summary>
        /// <param name="recognition">The recognition object containing the updated data.</param>
        /// <exception cref="ArgumentNullException">Thrown if the <paramref name="recognition"/> is null.</exception>
        void UpdateRecognition(Recognition recognition);

        /// <summary>
        /// Retrieves a list of recognition records that match the specified visibility and approval criteria.
        /// </summary>
        /// <param name="visible">When specified, filters records based on visibility (true for visible, false for hidden).</param>
        /// <param name="approved">When specified, filters records based on approval status (true for approved, false for unapproved).</param>
        /// <returns>A list of <see cref="Recognition"/> objects matching the specified criteria.</returns>
        List<Recognition> GetRecognitions(bool? visible = null, bool? approved = null);

        /// <summary>
        /// Retrieves a paginated list of recognition records for display on the dashboard,
        /// based on the specified search and filter criteria.
        /// </summary>
        /// <param name="page">The page number of the results to retrieve.</param>
        /// <param name="pageSize">The number of records to include in each page of results.</param>
        /// <param name="searchQuery">A search string to filter records by matching name, position, or other fields.</param>
        /// <param name="visibility">When specified, filters records based on visibility (true for visible, false for hidden).</param>
        /// <param name="isApproved">When specified, filters records based on approval status (true for approved, false for unapproved).</param>
        /// <param name="emailSent">When specified, filters records based on whether an email was sent (true for sent, false for not sent).</param>
        /// <returns>A <see cref="DashboardRecognitionsResponse"/> object containing the total count and the list of recognition records.</returns>
        DashboardRecognitionsResponse GetDashboardRecognitions(int page = 1, int pageSize = 50, string searchQuery = "", bool? visibility = null, bool? isApproved = null, bool? emailSent = null);
    }
}
