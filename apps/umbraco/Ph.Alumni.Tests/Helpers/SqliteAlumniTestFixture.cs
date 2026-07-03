using Microsoft.Data.Sqlite;
using NPoco;
using Ph.Alumni.Data;

namespace Ph.Alumni.Tests.Helpers;

internal sealed class SqliteAlumniTestFixture : IDisposable
{
    private readonly SqliteConnection connection;
    public IDatabase Database { get; }

    public SqliteAlumniTestFixture()
    {
        connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        Database = new Database(connection, DatabaseType.SQLite);
        CreateSchema();
    }

    /// <summary>
    /// Returns an <see cref="AlumniDbScope"/> over the in-memory connection.
    /// SQLite has no transaction-scope abstraction equivalent to Umbraco's
    /// <c>IScope</c>, so Complete/Dispose are no-ops — every command commits
    /// immediately as a normal NPoco / SQLite write.
    /// </summary>
    public AlumniDbScope CreateScope()
        => new(Database, () => { }, new NullDisposable());

    private sealed class NullDisposable : IDisposable
    {
        public void Dispose() { }
    }

    private void CreateSchema()
    {
        Database.Execute(@"
            CREATE TABLE hdAlumni (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                [Key] TEXT NOT NULL UNIQUE,
                Email TEXT NOT NULL UNIQUE,
                PasswordHash TEXT,
                FirstName TEXT,
                LastName TEXT,
                LastPosition TEXT,
                Location TEXT,
                Biography TEXT,
                VideoUrl TEXT,
                LinkUrl TEXT,
                Department TEXT,
                LastEmployedDate TEXT,
                PreferredCulture TEXT,
                Reason TEXT,
                Status INTEGER NOT NULL DEFAULT 0,
                FailedAttempts INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL,
                ApprovedAt TEXT,
                ApprovedByUserId INTEGER,
                LastLoginAt TEXT,
                LastPasswordResetRequestedAt TEXT
            );
            CREATE INDEX IX_hdAlumni_Status ON hdAlumni(Status);

            CREATE TABLE hdAlumniTag (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                AlumniId INTEGER NOT NULL,
                TagKey TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                UNIQUE (AlumniId, TagKey)
            );

            CREATE TABLE hdAlumniHistoricalTeam (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                AlumniId INTEGER NOT NULL,
                TeamKey TEXT NOT NULL,
                CreatedAt TEXT NOT NULL,
                UNIQUE (AlumniId, TeamKey)
            );
        ");
    }

    public void Dispose() => connection.Dispose();
}
