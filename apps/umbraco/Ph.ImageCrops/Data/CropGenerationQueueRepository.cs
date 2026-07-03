using Umbraco.Cms.Infrastructure.Scoping;

namespace Ph.ImageCrops.Data
{
    /// <summary>
    /// Repository for managing crop generation queue items
    /// </summary>
    public interface ICropGenerationQueueRepository
    {
        /// <summary>
        /// Add a new job to the queue.
        /// </summary>
        /// <param name="mediaId">Media node id</param>
        /// <param name="mediaKey">Media GUID</param>
        /// <param name="cropAliases">
        /// Optional set of crop aliases to scope regeneration to.
        /// When null or empty, all configured crops are regenerated (full pass).
        /// When merged with an existing row, a full-pass request (null) always wins over a scoped request.
        /// </param>
        void Enqueue(int mediaId, Guid mediaKey, IReadOnlyCollection<string>? cropAliases = null);

        /// <summary>
        /// Get the next pending job (oldest first)
        /// </summary>
        CropGenerationQueueItem? GetNextPending();

        /// <summary>
        /// Update job status to Processing
        /// </summary>
        void MarkProcessing(int id);

        /// <summary>
        /// Mark job as completed successfully
        /// </summary>
        void MarkComplete(int id);

        /// <summary>
        /// Mark job as failed and increment retry count
        /// </summary>
        void MarkFailed(int id, string errorMessage, int maxRetryCount);

        /// <summary>
        /// Get existing queue item for a media item
        /// </summary>
        CropGenerationQueueItem? GetByMediaId(int mediaId);

        /// <summary>
        /// Delete queue items for a media item
        /// </summary>
        void DeleteByMediaId(int mediaId);

        /// <summary>
        /// Get queue statistics
        /// </summary>
        QueueStats GetStats();

        /// <summary>
        /// Get failed jobs with details
        /// </summary>
        List<CropGenerationQueueItem> GetFailed(int count = 50);

        /// <summary>
        /// Get processing jobs with details
        /// </summary>
        List<CropGenerationQueueItem> GetProcessing(int count = 50);
    }

    public class CropGenerationQueueRepository : ICropGenerationQueueRepository
    {
        private readonly IScopeProvider _scopeProvider;

        public CropGenerationQueueRepository(IScopeProvider scopeProvider)
        {
            _scopeProvider = scopeProvider;
        }

        public void Enqueue(int mediaId, Guid mediaKey, IReadOnlyCollection<string>? cropAliases = null)
        {
            using var scope = _scopeProvider.CreateScope();
            var db = scope.Database;

            var normalizedAliases = NormalizeAliases(cropAliases);

            // Check if already exists
            var existing = db.SingleOrDefault<CropGenerationQueueItem>(
                "WHERE MediaId = @0",
                mediaId);

            if (existing == null)
            {
                var item = new CropGenerationQueueItem
                {
                    MediaId = mediaId,
                    MediaKey = mediaKey,
                    Status = "Pending",
                    RetryCount = 0,
                    CreatedUtc = DateTime.UtcNow,
                    CropAliases = normalizedAliases
                };

                db.Insert(item);
            }
            else
            {
                // Merge filter: full-pass (null) always wins; otherwise union sets
                existing.CropAliases = MergeAliasFilters(existing.CropAliases, normalizedAliases);
                existing.Status = "Pending";
                existing.RetryCount = 0;
                existing.CreatedUtc = DateTime.UtcNow;
                existing.ErrorMessage = null;
                existing.ProcessingStartedUtc = null;
                db.Update(existing);
            }

            scope.Complete();
        }

        private static string? NormalizeAliases(IReadOnlyCollection<string>? aliases)
        {
            if (aliases == null || aliases.Count == 0)
            {
                return null;
            }

            var distinct = aliases
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Select(a => a.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return distinct.Length == 0 ? null : JoinWithBareAliasDominance(distinct);
        }

        private static string? MergeAliasFilters(string? existing, string? incoming)
        {
            // null means "regenerate all" — absorbs any scoped filter
            if (existing == null || incoming == null)
            {
                return null;
            }

            var merged = existing.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Concat(incoming.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return merged.Length == 0 ? null : JoinWithBareAliasDominance(merged);
        }

        /// <summary>
        /// Sort tokens and drop any <c>Alias:WxH</c> token whose bare <c>Alias</c> is already present
        /// (bare alias covers every dimension of that alias, so the sized form is redundant).
        /// </summary>
        private static string JoinWithBareAliasDominance(string[] tokens)
        {
            var bareAliases = new HashSet<string>(
                tokens.Where(t => t.IndexOf(':') < 0),
                StringComparer.OrdinalIgnoreCase);

            var kept = tokens
                .Where(t =>
                {
                    var colon = t.IndexOf(':');
                    if (colon < 0) return true;
                    var alias = t.Substring(0, colon);
                    return !bareAliases.Contains(alias);
                })
                .OrderBy(a => a, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return string.Join(",", kept);
        }

        public CropGenerationQueueItem? GetNextPending()
        {
            using var scope = _scopeProvider.CreateScope();
            var db = scope.Database;

            var item = db.FirstOrDefault<CropGenerationQueueItem>(
                "WHERE Status = @0 ORDER BY CreatedUtc ASC",
                "Pending");

            scope.Complete();
            return item;
        }

        public void MarkProcessing(int id)
        {
            using var scope = _scopeProvider.CreateScope();
            var db = scope.Database;

            db.Update<CropGenerationQueueItem>(
                "SET Status = @0, ProcessingStartedUtc = @1 WHERE Id = @2",
                "Processing", DateTime.UtcNow, id);

            scope.Complete();
        }

        public void MarkComplete(int id)
        {
            using var scope = _scopeProvider.CreateScope();
            var db = scope.Database;

            // Delete the record instead of marking as Complete (transient queue pattern)
            db.Delete<CropGenerationQueueItem>("WHERE Id = @0", id);

            scope.Complete();
        }

        public void MarkFailed(int id, string errorMessage, int maxRetryCount)
        {
            using var scope = _scopeProvider.CreateScope();
            var db = scope.Database;

            var item = db.SingleOrDefault<CropGenerationQueueItem>("WHERE Id = @0", id);
            if (item != null)
            {
                item.RetryCount++;
                item.ErrorMessage = errorMessage;

                if (item.RetryCount >= maxRetryCount)
                {
                    item.Status = "Failed";
                    item.ProcessedUtc = DateTime.UtcNow;
                }
                else
                {
                    item.Status = "Pending"; // Retry
                }

                db.Update(item);
            }

            scope.Complete();
        }

        public CropGenerationQueueItem? GetByMediaId(int mediaId)
        {
            using var scope = _scopeProvider.CreateScope();
            var db = scope.Database;

            var item = db.SingleOrDefault<CropGenerationQueueItem>(
                "WHERE MediaId = @0 ORDER BY CreatedUtc DESC",
                mediaId);

            scope.Complete();
            return item;
        }

        public void DeleteByMediaId(int mediaId)
        {
            using var scope = _scopeProvider.CreateScope();
            var db = scope.Database;

            db.Delete<CropGenerationQueueItem>("WHERE MediaId = @0", mediaId);

            scope.Complete();
        }

        public QueueStats GetStats()
        {
            using var scope = _scopeProvider.CreateScope();
            var db = scope.Database;

            var stats = new QueueStats
            {
                Pending = db.ExecuteScalar<int>($"SELECT COUNT(*) FROM {CropGenerationQueueItem.TableName} WHERE Status = 'Pending'"),
                Processing = db.ExecuteScalar<int>($"SELECT COUNT(*) FROM {CropGenerationQueueItem.TableName} WHERE Status = 'Processing'"),
                Failed = db.ExecuteScalar<int>($"SELECT COUNT(*) FROM {CropGenerationQueueItem.TableName} WHERE Status = 'Failed'")
            };

            scope.Complete();
            return stats;
        }

        public List<CropGenerationQueueItem> GetFailed(int count = 50)
        {
            using var scope = _scopeProvider.CreateScope();
            var db = scope.Database;

            var items = db.Fetch<CropGenerationQueueItem>(
                "WHERE Status = @0 ORDER BY ProcessedUtc DESC",
                "Failed").Take(count).ToList();

            scope.Complete();
            return items;
        }

        public List<CropGenerationQueueItem> GetProcessing(int count = 50)
        {
            using var scope = _scopeProvider.CreateScope();
            var db = scope.Database;

            var items = db.Fetch<CropGenerationQueueItem>(
                "WHERE Status = @0 ORDER BY CreatedUtc ASC",
                "Processing").Take(count).ToList();

            scope.Complete();
            return items;
        }
    }

    /// <summary>
    /// Queue statistics for dashboard
    /// </summary>
    public class QueueStats
    {
        public int Pending { get; set; }
        public int Processing { get; set; }
        public int Failed { get; set; }
    }
}
