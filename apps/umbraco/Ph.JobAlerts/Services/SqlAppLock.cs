using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Infrastructure.Persistence;

namespace Ph.JobAlerts.Services
{
    /// <summary>
    /// SQL Server <c>sp_getapplock</c> implementation of <see cref="ISqlAppLock"/>.
    /// Uses a session-scoped lock so the lock is automatically released if the holding instance crashes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Each acquisition gets its own dedicated <see cref="SqlConnection"/> — deliberately not reusing the
    /// NPoco-managed connection from <c>IScope</c>. Reasons:
    /// </para>
    /// <list type="bullet">
    ///   <item><description>
    ///     <c>sp_getapplock @LockOwner='Session'</c> binds the lock to the SQL session. The lock is released
    ///     when the session ends, which happens cleanly when we close our dedicated connection on dispose.
    ///   </description></item>
    ///   <item><description>
    ///     Reusing the scope's connection ran into NPoco transaction enrolment issues: <c>SqlCommand</c>
    ///     refuses to execute against a connection with a pending ambient transaction unless the command is
    ///     enrolled in it, and the scope's transaction state isn't ours to mess with.
    ///   </description></item>
    ///   <item><description>
    ///     A dedicated connection means the lock is genuinely independent of any work the cycle does —
    ///     which is exactly the semantics <c>sp_getapplock</c> is designed for.
    ///   </description></item>
    /// </list>
    /// <para>
    /// Disposing the handle calls <c>sp_releaseapplock</c> against the same connection, then closes it.
    /// If the process crashes before dispose, SQL Server tears down the session and the lock is freed too.
    /// </para>
    /// </remarks>
    public sealed class SqlAppLock : ISqlAppLock
    {
        private readonly IUmbracoDatabaseFactory databaseFactory;
        private readonly ILogger<SqlAppLock> logger;

        public SqlAppLock(IUmbracoDatabaseFactory databaseFactory, ILogger<SqlAppLock> logger)
        {
            this.databaseFactory = databaseFactory ?? throw new ArgumentNullException(nameof(databaseFactory));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<IAsyncDisposable?> TryAcquireAsync(string resource, TimeSpan timeout, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(resource);
            cancellationToken.ThrowIfCancellationRequested();

            var connectionString = databaseFactory.ConnectionString;
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                logger.LogWarning("SqlAppLock: no Umbraco connection string available. Skipping cross-instance coordination for '{Resource}'.", resource);
                return null;
            }

            var connection = new SqlConnection(connectionString);

            try
            {
                await connection.OpenAsync(cancellationToken);

                var lockTimeoutMs = (int)Math.Min(int.MaxValue, Math.Max(0, timeout.TotalMilliseconds));

                var result = await ExecuteAppLockProcedureAsync(
                    connection,
                    procedureName: "sp_getapplock",
                    resource: resource,
                    extraParameters: new[]
                    {
                        ("@LockMode", (object)"Exclusive"),
                        ("@LockOwner", "Session"),
                        ("@LockTimeout", lockTimeoutMs),
                    },
                    cancellationToken);

                // Return values:  0 = granted immediately, 1 = granted after wait,
                // -1 = timeout, -2 = cancelled, -3 = deadlock victim, -999 = validation/other error.
                if (result < 0)
                {
                    logger.LogInformation("SqlAppLock: failed to acquire '{Resource}' (sp_getapplock returned {Result}).", resource, result);
                    await connection.DisposeAsync();
                    return null;
                }

                logger.LogDebug("SqlAppLock: acquired '{Resource}' (sp_getapplock returned {Result}).", resource, result);
                return new Handle(connection, resource, logger);
            }
            catch
            {
                await connection.DisposeAsync();
                throw;
            }
        }

        private static async Task<int> ExecuteAppLockProcedureAsync(
            SqlConnection connection,
            string procedureName,
            string resource,
            IReadOnlyList<(string Name, object Value)> extraParameters,
            CancellationToken cancellationToken)
        {
            await using var cmd = connection.CreateCommand();
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandText = procedureName;

            var resourceParam = cmd.CreateParameter();
            resourceParam.ParameterName = "@Resource";
            resourceParam.Value = resource;
            cmd.Parameters.Add(resourceParam);

            foreach (var (name, value) in extraParameters)
            {
                var p = cmd.CreateParameter();
                p.ParameterName = name;
                p.Value = value;
                cmd.Parameters.Add(p);
            }

            // sp_getapplock and sp_releaseapplock both return an int via the procedure's return value.
            // We capture it through a ReturnValue parameter rather than a SELECT — same shape as the
            // documented call pattern in SQL Server Books Online.
            var returnParam = cmd.CreateParameter();
            returnParam.ParameterName = "@RETURN_VALUE";
            returnParam.Direction = ParameterDirection.ReturnValue;
            cmd.Parameters.Add(returnParam);

            await cmd.ExecuteNonQueryAsync(cancellationToken);

            return returnParam.Value is int code ? code : -999;
        }

        private sealed class Handle : IAsyncDisposable
        {
            private readonly SqlConnection connection;
            private readonly string resource;
            private readonly ILogger logger;
            private int disposed;

            public Handle(SqlConnection connection, string resource, ILogger logger)
            {
                this.connection = connection;
                this.resource = resource;
                this.logger = logger;
            }

            public async ValueTask DisposeAsync()
            {
                if (Interlocked.Exchange(ref disposed, 1) != 0)
                {
                    return;
                }

                try
                {
                    await ExecuteAppLockProcedureAsync(
                        connection,
                        procedureName: "sp_releaseapplock",
                        resource: resource,
                        extraParameters: new[] { ("@LockOwner", (object)"Session") },
                        cancellationToken: CancellationToken.None);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "SqlAppLock: error releasing '{Resource}'. Closing the connection will end the session and SQL Server will free the lock.", resource);
                }
                finally
                {
                    await connection.DisposeAsync();
                }
            }
        }
    }
}
