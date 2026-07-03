using System.Text;
using Ph.Recognitions.Models;
using Ph.Recognitions.Models.Dashboard;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.Recognitions.Services
{
    /// <summary>
    /// Service for persisting recognitions in a database
    /// </summary>
    internal class DatabaseStorageService : IStorageService
    {
        private readonly IScopeProvider _scopeProvider;

        public DatabaseStorageService(IScopeProvider scopeProvider)
        {
            _scopeProvider = scopeProvider;
        }

        /// <summary>
        /// Inserts a new recognition record into the database.
        /// </summary>
        /// <param name="recognition">The recognition object containing the data to be saved.</param>
        /// <returns>The created <see cref="Recognition"/> object with the database-generated ID.</returns>
        public Recognition CreateRecognition(Recognition recognition)
        {
            ArgumentNullException.ThrowIfNull(recognition);

            using (var scope = _scopeProvider.CreateScope(autoComplete: true))
            {
                scope.Database.Insert(recognition);

                return recognition;
            }
        }

        /// <summary>
        /// Deletes a recognition record from the database by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the recognition to be deleted.</param>
        /// <returns>The number of records deleted. Returns 1 if the record was successfully deleted, otherwise 0.</returns>
        public int DeleteRecognition(int id)
        {
            using (var scope = _scopeProvider.CreateScope(autoComplete: true))
            {
                return scope.Database.Delete<Recognition>(id);
            }
        }

        /// <summary>
        /// Retrieves a list of recognition records that match the specified visibility and approval criteria.
        /// </summary>
        /// <param name="visible">When specified, filters records based on visibility (true for visible, false for hidden).</param>
        /// <param name="approved">When specified, filters records based on approval status (true for approved, false for unapproved).</param>
        /// <returns>A list of <see cref="Recognition"/> objects matching the specified criteria.</returns>
        public List<Recognition> GetRecognitions(bool? visible = null, bool? approved = null)
        {
            using (var scope = _scopeProvider.CreateScope(autoComplete: true))
            {
                string sql = CreateQuery("", visible, approved);

                return scope.Database.Fetch<Recognition>(sql);
            }
        }

        /// <summary>
        /// Retrieves a specific recognition record by its unique identifier.
        /// </summary>
        /// <typeparam name="T">The type of recognition to retrieve, which must inherit from <see cref="Recognition"/>.</typeparam>
        /// <param name="id">The unique identifier of the recognition.</param>
        /// <returns>The <see cref="Recognition"/> object if found, or null if no matching record is found.</returns>
        public T? GetRecognition<T>(int id) where T : Recognition
        {
            using (var scope = _scopeProvider.CreateScope(autoComplete: true))
            {
                return scope.Database.SingleOrDefaultById<T>(id);
            }
        }

        /// <summary>
        /// Updates an existing recognition record in the database.
        /// </summary>
        /// <param name="recognition">The recognition object containing the updated data.</param>
        /// <exception cref="ArgumentNullException">Thrown if the <paramref name="recognition"/> is null.</exception>
        public void UpdateRecognition(Recognition recognition)
        {
            ArgumentNullException.ThrowIfNull(recognition);

            using (var scope = _scopeProvider.CreateScope(autoComplete: true))
            {
                scope.Database.Update(recognition);
            }
        }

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
        public DashboardRecognitionsResponse GetDashboardRecognitions(
            int page = 1,
            int pageSize = 50,
            string searchQuery = "",
            bool? visibility = null,
            bool? isApproved = null,
            bool? emailSent = null)
        {
            using (var scope = _scopeProvider.CreateScope(autoComplete: true))
            {
                return new DashboardRecognitionsResponse
                {
                    TotalCount = GetRecognitionsCount(searchQuery, scope, visibility, isApproved, emailSent),
                    Items = GetRecognitionsResult<DashboardRecognition>(searchQuery, page, pageSize, scope, visibility, isApproved, emailSent)
                };
            }
        }

        /// <summary>
        /// Retrieves the total count of recognition records that match the specified search and filter criteria.
        /// </summary>
        /// <param name="searchQuery">A search string to filter records by matching name, position, or other fields.</param>
        /// <param name="scope">The database scope for executing the query.</param>
        /// <param name="visibility">When specified, filters records based on visibility (true for visible, false for hidden).</param>
        /// <param name="isApproved">When specified, filters records based on approval status (true for approved, false for unapproved).</param>
        /// <param name="emailSent">When specified, filters records based on whether an email was sent (true for sent, false for not sent).</param>
        /// <returns>The total count of recognition records that match the specified criteria.</returns>
        private static int GetRecognitionsCount(string searchQuery, IScope scope, bool? visibility = null, bool? isApproved = null, bool? emailSent = null)
        {
            var countQuery = $"SELECT COUNT(*) FROM {RecognitionsConfig.RecognitionsTableName}";

            countQuery += CreateQuery(searchQuery, visibility, isApproved, emailSent);

            var count = scope.Database.ExecuteScalar<int>(countQuery, new { searchQuery = $"%{searchQuery}%" });
            return count;
        }

        /// <summary>
        /// Retrieves a paginated list of recognition records that match the specified search and filter criteria.
        /// </summary>
        /// <typeparam name="T">The type of recognition to retrieve, which must inherit from <see cref="Recognition"/>.</typeparam>
        /// <param name="searchQuery">A search string to filter records by matching name, position, or other fields.</param>
        /// <param name="page">The page number of the results to retrieve.</param>
        /// <param name="pageSize">The number of records to include in each page of results.</param>
        /// <param name="scope">The database scope for executing the query.</param>
        /// <param name="visibility">When specified, filters records based on visibility (true for visible, false for hidden).</param>
        /// <param name="isApproved">When specified, filters records based on approval status (true for approved, false for unapproved).</param>
        /// <param name="emailSent">When specified, filters records based on whether an email was sent (true for sent, false for not sent).</param>
        /// <returns>A list of <typeparamref name="T"/> objects representing the recognition records that match the specified criteria.</returns>
        private static List<T> GetRecognitionsResult<T>(string searchQuery, int page, int pageSize, IScope scope, bool? visibility = null, bool? isApproved = null, bool? emailSent = null) where T : Recognition
        {
            var sql = $"SELECT * FROM {RecognitionsConfig.RecognitionsTableName}";

            sql += CreateQuery(searchQuery, visibility, isApproved, emailSent);

            sql += " ORDER BY Id DESC";

            var items = scope.Database.Fetch<T>(page, pageSize, sql, new { searchQuery = $"%{searchQuery}%" });

            return items;
        }

        /// <summary>
        /// Generates a SQL query string for filtering recognition records based on search criteria and various filters.
        /// </summary>
        /// <param name="searchQuery">A search string to filter records by matching name, position, or other fields.</param>
        /// <param name="visibility">When specified, filters records based on visibility (true for visible, false for hidden).</param>
        /// <param name="isApproved">When specified, filters records based on approval status (true for approved, false for unapproved).</param>
        /// <param name="emailSent">When specified, filters records based on whether an email was sent (true for sent, false for not sent).</param>
        /// <returns>A SQL query string for fetching recognition records with the specified filters.</returns>
        private static string CreateQuery(string searchQuery, bool? visibility = null, bool? isApproved = null, bool? emailSent = null)
        {
            var sql = new StringBuilder();

            if (!string.IsNullOrEmpty(searchQuery))
            {
                sql.Append($" WHERE (Name LIKE @searchQuery " +
                    $"OR Position LIKE @searchQuery " +
                    $"OR RecipientsName LIKE @searchQuery " +
                    $"OR RecipientsEmail LIKE @searchQuery " +
                    $"OR Pillar LIKE @searchQuery " +
                    $"OR Message LIKE @searchQuery) ");
            }

            if (visibility.HasValue)
            {
                if (sql.Length == 0)
                    sql.Append(" WHERE ");
                else
                    sql.Append(" AND ");

                sql.Append($" Visible = {(visibility.Value ? 1 : 0)}");
            }

            if (isApproved.HasValue)
            {
                if (sql.Length == 0)
                    sql.Append(" WHERE ");
                else
                    sql.Append(" AND ");

                sql.Append($" ApprovedDateUtc {(isApproved.Value ? "IS NOT NULL" : "IS NULL")}");
            }

            if (emailSent.HasValue)
            {
                if (sql.Length == 0)
                    sql.Append(" WHERE ");
                else
                    sql.Append(" AND ");

                sql.Append($" EmailSentDateUtc {(emailSent.Value ? "IS NOT NULL" : "IS NULL")}");
            }

            return sql.ToString();
        }
    }
}
