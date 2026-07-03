using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Ph.BasePackage.Configuration;
using Ph.BasePackage.Helpers;
using Ph.ConfigProviders.Models;

namespace Ph.ConfigProviders.Services
{
    /// <summary>
    /// Used to perform CRUD operations from the <see cref="DatabaseConfigurationProvider"/>
    /// </summary>
    /// <remarks>
    /// This uses low-level ADO.NET as Umbraco won't be full initialised when this is run
    /// </remarks>
    public sealed partial class DatabaseSettingsService : IDatabaseFileSettingsService
    {
        private readonly string connectionString;
        private readonly string encryptionKey;
        private readonly string env;
        private readonly SimpleEncryption encrypter;
        private static readonly Regex validateKeyRegex = ValidateKeyRegex();

        /// <param name="connectionString">The DB connection string</param>
        /// <param name="environment">The environment name eg. Development</param>
        /// <param name="encryptionKey">The 32 byte key used to encrypt/decrypt database values</param>
        public DatabaseSettingsService(string connectionString, string environment, string encryptionKey)
        {
            this.connectionString = connectionString;
            this.encryptionKey = encryptionKey;
            this.env = string.IsNullOrEmpty(environment) ? DatabaseSettingsConfig.EnvAllValue : environment[..1].ToUpperInvariant();
            this.encrypter = new SimpleEncryption(encryptionKey);
        }

        /// <summary>
        /// Gets the global settings and the current environment (set in the constructor) and then combines them.
        /// Environment specific keys override the global ones.
        /// </summary>
        /// <returns>A list of the settings</returns>
        public List<DatabaseSetting> GetCurrentSettings()
        {
            var allSettings = GetSettingsFor(DatabaseSettingsConfig.EnvAllValue).ToDictionary(i => i.Id, v => v.Value);

            var envSettings = GetSettingsFor(this.env);

            foreach (var setting in envSettings)
            {
                if (allSettings.ContainsKey(setting.Id))
                {
                    allSettings[setting.Id] = setting.Value;
                }
                else
                {
                    allSettings.Add(setting.Id, setting.Value);
                }
            }

            return allSettings.Select(kv => new DatabaseSetting(kv.Key, encrypter.Decrypt(kv.Value ?? string.Empty))).ToList();
        }

        /// <summary>
        /// Gets the settings for a given environment
        /// </summary>
        /// <param name="environment">The environment name (Production, Staging, Development) - if left empty defaults to just the common "all" settings</param>
        /// <returns>A list of the matching settings</returns>
        public List<DatabaseSetting> GetSettingsFor(string? environment)
        {
            var currentEnv = GetEnvFromEnvironmentName(environment);

            string query = $"SELECT Id, Value " +
                $"FROM {DatabaseSettingsConfig.SettingsTableName} " +
                $"WHERE Env = @env AND ValueType = @valueType";

            return ExecuteDatabaseSettingQuery(query, currentEnv);
        }

        /// <summary>
        /// Gets the settings for the back-office listing for a given environment. This doesn't include the value but has the updated date.
        /// </summary>
        /// <param name="environment">The environment name (Production, Staging, Development) - if left empty defaults to just the common "all" settings</param>
        /// <returns>A list of the matching settings</returns>
        public List<DatabaseSettingList> GetSettingsListFor(string? environment)
        {
            var currentEnv = GetEnvFromEnvironmentName(environment);

            string query = $"SELECT Id, Env, Updated, Deletable, ValueType, FileName, ContentType, ContentLength, Sha256Hash " +
                $"FROM {DatabaseSettingsConfig.SettingsTableName} " +
                $"WHERE Env = @env ORDER BY Id";

            return ExecuteDatabaseSettingListQuery(query, currentEnv);
        }

        /// <summary>
        /// Gets a single setting based on the key and the environment identifier code
        /// </summary>
        /// <param name="id">The key</param>
        /// <param name="env">The environment code eg. P for Production</param>
        /// <returns>A setting or null if not found</returns>
        public DatabaseSettingEdit? GetSetting(string id, char env)
        {
            string query = $"SELECT S.Id, S.Env, S.Updated, S.UserId, U.UserName, U.UserLogin, S.Deletable, S.ValueType, S.FileName, S.ContentType, S.ContentLength, S.Sha256Hash " +
                $"FROM {DatabaseSettingsConfig.SettingsTableName} S INNER JOIN umbracoUser U ON S.UserId = U.Id " +
                $"WHERE S.Id = @id AND S.Env = @env";

            DatabaseSettingEdit? setting = null;

            using SqlConnection connection = new(connectionString);
            using SqlCommand command = new(query, connection);
            command.Parameters.AddWithValue("id", id);
            command.Parameters.AddWithValue("env", env);

            connection.Open();

            using SqlDataReader reader = command.ExecuteReader(CommandBehavior.SingleRow);
            if (reader.Read())
            {
                setting = new DatabaseSettingEdit
                {
                    Id = reader.GetString(0),
                    Env = reader.GetString(1)[0],
                    Updated = reader.GetDateTime(2),
                    UserId = reader.GetInt32(3),
                    UserName = reader.GetString(4),
                    UserLogin = reader.GetString(5),
                    Deletable = reader.GetBoolean(6),
                    ValueType = reader.GetString(7),
                    FileName = reader.IsDBNull(8) ? null : reader.GetString(8),
                    ContentType = reader.IsDBNull(9) ? null : reader.GetString(9),
                    ContentLength = reader.IsDBNull(10) ? null : reader.GetInt64(10),
                    Sha256Hash = reader.IsDBNull(11) ? null : reader.GetString(11)
                };
            }

            return setting;
        }

        /// <summary>
        /// Updates a setting. The value is encrypted.
        /// </summary>
        /// <param name="setting">The setting to update</param>
        /// <returns>A response</returns>
        public UpdateResponse UpdateSetting(DatabaseSettingEdit setting)
        {
            UpdateResponse response = new();

            if (string.IsNullOrEmpty(setting.Id))
            {
                response.Message = "Cannot update the setting as no key (Id) supplied.";
                return response;
            }

            // When no new Value is supplied, only the Deletable flag is updated. This allows toggling
            // the flag on existing settings (including File settings) without re-entering the value.
            bool valueOnlyDeletableUpdate = setting.Value == null;

            string query = valueOnlyDeletableUpdate
                ? $"UPDATE {DatabaseSettingsConfig.SettingsTableName} " +
                    $"SET UserId = @userId, Updated = @updated, Deletable = @deletable " +
                    $"WHERE Id = @id AND Env = @env;"
                : $"UPDATE {DatabaseSettingsConfig.SettingsTableName} " +
                    $"SET Value = @value, ValueType = @valueType, BinaryValue = NULL, FileName = NULL, ContentType = NULL, ContentLength = NULL, Sha256Hash = NULL, UserId = @userId, Updated = @updated, Deletable = @deletable " +
                    $"WHERE Id = @id AND Env = @env;";

            try
            {
                using SqlConnection connection = new(connectionString);
                using SqlCommand command = new(query, connection);
                if (!valueOnlyDeletableUpdate)
                {
                    command.Parameters.AddWithValue("value", encrypter.Encrypt(setting.Value!.Trim()));
                    command.Parameters.AddWithValue("valueType", DatabaseSettingsConfig.ValueTypeText);
                }
                command.Parameters.AddWithValue("userId", setting.UserId);
                command.Parameters.AddWithValue("id", setting.Id);
                command.Parameters.AddWithValue("env", setting.Env);
                command.Parameters.AddWithValue("updated", DateTime.Now);
                command.Parameters.AddWithValue("deletable", setting.Deletable);

                connection.Open();
                int rows = command.ExecuteNonQuery();

                var environment = GetEnvironmentNameFromEnv(setting.Env);

                if (rows > 0)
                {
                    response.Success = true;
                    response.Message = $"Updated {setting.Id} in {environment}.";
                }
                else
                {
                    response.Success = false;
                    response.Message = $"Didn't update key as no rows found for {setting.Id} in {environment}.";
                }
            }
            catch (SqlException ex)
            {
                response.Success = false;
                response.Message = $"Error updating {setting.Id} in Environment {env}: {ex.Message}";
            }

            return response;
        }

        /// <summary>
        /// Creates a new settings. The value is encrypted.
        /// </summary>
        /// <param name="setting">The setting to create</param>
        /// <returns>A creation response</returns>
        public UpdateResponse CreateSetting(DatabaseSettingEdit setting)
        {
            UpdateResponse response = new();

            if (string.IsNullOrEmpty(setting.Id))
            {
                response.Message = "The setting key (id) cannot be null or empty";
                return response;
            }

            if (!validateKeyRegex.IsMatch(setting.Id))
            {
                response.Message = "The setting key should only contain Letters, Numbers and the Colon character";
                return response;
            }

            if (setting.Value == null)
            {
                response.Message = $"The value for setting {setting.Id} cannot be null";
                return response;
            }

            char env = GetEnvFromEnvironmentName(setting.Environment);

            var existing = GetSetting(setting.Id.Trim(), env);

            if (existing != null)
            {
                response.Message = $"Cannot insert duplicate. An existing setting with the same key of {setting.Id} already exists in this environment";
                return response;
            }

            string query = $"INSERT INTO {DatabaseSettingsConfig.SettingsTableName} (Id, Env, Value, ValueType, UserId, Updated, Deletable) VALUES (@id, @env, @value, @valueType, @userId, @updated, @deletable);";

            try
            {
                using SqlConnection connection = new(connectionString);
                using SqlCommand command = new(query, connection);
                command.Parameters.AddWithValue("id", setting.Id.Trim());
                command.Parameters.AddWithValue("value", encrypter.Encrypt(setting.Value.Trim()));
                command.Parameters.AddWithValue("valueType", DatabaseSettingsConfig.ValueTypeText);
                command.Parameters.AddWithValue("userId", setting.UserId);
                command.Parameters.AddWithValue("env", env);
                command.Parameters.AddWithValue("updated", DateTime.Now);
                command.Parameters.AddWithValue("deletable", setting.Deletable);

                connection.Open();
                int rows = command.ExecuteNonQuery();

                var environment = GetEnvironmentNameFromEnv(env);

                if (rows > 0)
                {
                    response.Success = true;
                    response.Message = $"Created {setting.Id} in {environment}";
                }
                else
                {
                    response.Success = false;
                    response.Message = $"Couldn't create the new setting {setting.Id} in {environment} - something went wrong...";
                }
            }
            catch (SqlException ex)
            {
                response.Success = false;
                response.Message = $"Error creating {setting.Id} in Environment {env}: {ex.Message}";
            }

            return response;
        }

        /// <summary>
        /// Imports multiple settings from appsettings-style JSON.
        /// </summary>
        /// <param name="request">The import request.</param>
        /// <returns>The import response.</returns>
        public BulkImportResponse ImportSettings(BulkImportRequest request)
        {
            BulkImportResponse response = new();

            if (string.IsNullOrWhiteSpace(request.Json))
            {
                response.Message = "No JSON content was supplied.";
                response.Errors.Add(response.Message);
                return response;
            }

            if (!TryParseImportEntries(request.Json, request.WrapInPhCreative, out List<BulkImportEntry> entries, out List<string> errors, out bool repairedJson, out bool _))
            {
                response.Message = "The JSON could not be imported.";
                response.Errors.AddRange(errors);
                return response;
            }

            response.RepairedJson = repairedJson;

            char environmentCode = GetEnvFromEnvironmentName(request.Environment);

            foreach (BulkImportEntry entry in entries)
            {
                if (GetSetting(entry.Key, environmentCode) != null)
                {
                    response.SkippedKeys.Add(entry.Key);
                    continue;
                }

                UpdateResponse createResponse = CreateSetting(new DatabaseSettingEdit
                {
                    Id = entry.Key,
                    Value = entry.Value,
                    Environment = request.Environment,
                    UserId = request.UserId,
                    Deletable = request.Deletable
                });

                if (createResponse.Success)
                {
                    response.CreatedKeys.Add(entry.Key);
                }
                else
                {
                    response.Errors.Add(createResponse.Message);
                }
            }

            response.CreatedCount = response.CreatedKeys.Count;
            response.SkippedCount = response.SkippedKeys.Count;
            response.Success = response.Errors.Count == 0;
            response.Message = response.Success
                ? $"Imported {response.CreatedCount} setting(s) and skipped {response.SkippedCount} existing setting(s)."
                : $"The import completed with {response.Errors.Count} error(s). Imported {response.CreatedCount} setting(s) and skipped {response.SkippedCount} existing setting(s).";

            return response;
        }

        /// <summary>
        /// Gets the encrypted value for a key
        /// </summary>
        /// <param name="key">The encryption key</param>
        /// <param name="id">The Id</param>
        /// <param name="env">The environment</param>
        /// <returns>The value or null if not found</returns>
        public string? GetEncryptedValue(string key, string id, char env)
        {
            if (!ValidateEncryptionKey(key))
            {
                return null;
            }

            string query = $"SELECT Value FROM {DatabaseSettingsConfig.SettingsTableName} WHERE Id = @id AND Env = @env";

            string? rawValue = null;

            using SqlConnection connection = new(connectionString);
            using SqlCommand command = new(query, connection);
            command.Parameters.AddWithValue("id", id);
            command.Parameters.AddWithValue("env", env);
            connection.Open();

            using SqlDataReader reader = command.ExecuteReader(CommandBehavior.SingleRow);
            if (reader.Read())
            {
                rawValue = reader.GetString(0);
            }

            return rawValue != null ? encrypter.Decrypt(rawValue) : null;
        }

        public async Task<DatabaseFileSetting?> GetCurrentFileAsync(string id, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            string query = $"SELECT TOP 1 Id, Env, BinaryValue, FileName, ContentType, ContentLength, Sha256Hash " +
                $"FROM {DatabaseSettingsConfig.SettingsTableName} " +
                $"WHERE Id = @id AND ValueType = @valueType AND Env IN (@allEnv, @currentEnv) " +
                $"ORDER BY CASE WHEN Env = @currentEnv THEN 0 ELSE 1 END";

            using SqlConnection connection = new(connectionString);
            using SqlCommand command = new(query, connection);
            command.Parameters.AddWithValue("id", id);
            command.Parameters.AddWithValue("valueType", DatabaseSettingsConfig.ValueTypeFile);
            command.Parameters.AddWithValue("allEnv", DatabaseSettingsConfig.EnvAllValue[0]);
            command.Parameters.AddWithValue("currentEnv", this.env[0]);

            await connection.OpenAsync(cancellationToken);

            using SqlDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);
            return await ReadFileSettingAsync(reader, cancellationToken);
        }

        public async Task<DatabaseFileSetting?> GetFileAsync(string id, char env, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            string query = $"SELECT Id, Env, BinaryValue, FileName, ContentType, ContentLength, Sha256Hash " +
                $"FROM {DatabaseSettingsConfig.SettingsTableName} " +
                $"WHERE Id = @id AND Env = @env AND ValueType = @valueType";

            using SqlConnection connection = new(connectionString);
            using SqlCommand command = new(query, connection);
            command.Parameters.AddWithValue("id", id);
            command.Parameters.AddWithValue("env", env);
            command.Parameters.AddWithValue("valueType", DatabaseSettingsConfig.ValueTypeFile);

            await connection.OpenAsync(cancellationToken);

            using SqlDataReader reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);
            return await ReadFileSettingAsync(reader, cancellationToken);
        }

        public async Task<DatabaseFileSettingSaveResult> SaveFileAsync(DatabaseFileSettingSave setting, CancellationToken cancellationToken = default)
        {
            DatabaseFileSettingSaveResult response = new();

            if (string.IsNullOrWhiteSpace(setting.Id))
            {
                response.Message = "The file setting key (id) cannot be null or empty";
                return response;
            }

            if (!validateKeyRegex.IsMatch(setting.Id))
            {
                response.Message = "The file setting key should only contain Letters, Numbers and the Colon character";
                return response;
            }

            if (setting.Content.Length == 0)
            {
                response.Message = $"No file content was supplied for {setting.Id}";
                return response;
            }

            char env = setting.Env == default ? GetEnvFromEnvironmentName(setting.Environment) : setting.Env;
            var existing = GetSetting(setting.Id.Trim(), env);
            var now = DateTime.Now;
            var encryptedBytes = encrypter.Encrypt(setting.Content);
            var hash = GetSha256Hash(setting.Content);

            string query = existing == null
                ? $"INSERT INTO {DatabaseSettingsConfig.SettingsTableName} (Id, Env, Value, ValueType, BinaryValue, FileName, ContentType, ContentLength, Sha256Hash, UserId, Updated, Deletable) VALUES (@id, @env, NULL, @valueType, @binaryValue, @fileName, @contentType, @contentLength, @sha256Hash, @userId, @updated, @deletable);"
                : $"UPDATE {DatabaseSettingsConfig.SettingsTableName} SET Value = NULL, ValueType = @valueType, BinaryValue = @binaryValue, FileName = @fileName, ContentType = @contentType, ContentLength = @contentLength, Sha256Hash = @sha256Hash, UserId = @userId, Updated = @updated, Deletable = @deletable WHERE Id = @id AND Env = @env;";

            try
            {
                using SqlConnection connection = new(connectionString);
                using SqlCommand command = new(query, connection);
                command.Parameters.AddWithValue("id", setting.Id.Trim());
                command.Parameters.AddWithValue("env", env);
                command.Parameters.AddWithValue("valueType", DatabaseSettingsConfig.ValueTypeFile);
                command.Parameters.Add("binaryValue", SqlDbType.VarBinary, -1).Value = encryptedBytes;
                command.Parameters.AddWithValue("fileName", Path.GetFileName(setting.FileName));
                command.Parameters.AddWithValue("contentType", string.IsNullOrWhiteSpace(setting.ContentType) ? DBNull.Value : setting.ContentType);
                command.Parameters.AddWithValue("contentLength", setting.Content.LongLength);
                command.Parameters.AddWithValue("sha256Hash", hash);
                command.Parameters.AddWithValue("userId", setting.UserId);
                command.Parameters.AddWithValue("updated", now);
                command.Parameters.AddWithValue("deletable", setting.Deletable);

                await connection.OpenAsync(cancellationToken);
                int rows = await command.ExecuteNonQueryAsync(cancellationToken);

                var environment = GetEnvironmentNameFromEnv(env);

                response.Success = rows > 0;
                response.Message = response.Success
                    ? $"{(existing == null ? "Created" : "Updated")} file setting {setting.Id} in {environment}."
                    : $"Didn't save file setting as no rows were changed for {setting.Id} in {environment}.";
            }
            catch (SqlException ex)
            {
                response.Success = false;
                response.Message = $"Error saving file setting {setting.Id} in Environment {env}: {ex.Message}";
            }

            return response;
        }

        /// <summary>
        /// Copies a single setting from one environment row to another. Skips if the target row already exists.
        /// Encrypted values are copied as-is in SQL so the encryption key is never read or re-applied here.
        /// </summary>
        /// <param name="request">The copy request.</param>
        /// <returns>A response describing whether the copy happened.</returns>
        public UpdateResponse CopySetting(CopySettingRequest request)
        {
            UpdateResponse response = new();

            if (string.IsNullOrWhiteSpace(request.Id))
            {
                response.Message = "No Id supplied.";
                return response;
            }

            if (request.SourceEnv == default || request.TargetEnv == default)
            {
                response.Message = "Source and target environments must both be supplied.";
                return response;
            }

            if (request.SourceEnv == request.TargetEnv)
            {
                response.Message = "Source and target environments cannot be the same.";
                return response;
            }

            string sourceEnvName = GetEnvironmentNameFromEnv(request.SourceEnv);
            string targetEnvName = GetEnvironmentNameFromEnv(request.TargetEnv);

            if (GetSetting(request.Id, request.TargetEnv) != null)
            {
                response.Message = $"A setting with key {request.Id} already exists in {targetEnvName}. Delete it first if you want to replace it.";
                return response;
            }

            string query = $"INSERT INTO {DatabaseSettingsConfig.SettingsTableName} " +
                $"(Id, Env, Value, ValueType, BinaryValue, FileName, ContentType, ContentLength, Sha256Hash, UserId, Updated, Deletable) " +
                $"SELECT Id, @targetEnv, Value, ValueType, BinaryValue, FileName, ContentType, ContentLength, Sha256Hash, @userId, @updated, Deletable " +
                $"FROM {DatabaseSettingsConfig.SettingsTableName} " +
                $"WHERE Id = @id AND Env = @sourceEnv;";

            try
            {
                using SqlConnection connection = new(connectionString);
                using SqlCommand command = new(query, connection);
                command.Parameters.AddWithValue("id", request.Id);
                command.Parameters.AddWithValue("sourceEnv", request.SourceEnv);
                command.Parameters.AddWithValue("targetEnv", request.TargetEnv);
                command.Parameters.AddWithValue("userId", request.UserId);
                command.Parameters.AddWithValue("updated", DateTime.Now);

                connection.Open();
                int rows = command.ExecuteNonQuery();

                if (rows > 0)
                {
                    response.Success = true;
                    response.Message = $"Copied {request.Id} from {sourceEnvName} to {targetEnvName}.";
                }
                else
                {
                    response.Message = $"No source row was found for {request.Id} in {sourceEnvName}.";
                }
            }
            catch (SqlException ex)
            {
                response.Message = $"Error copying {request.Id} from {sourceEnvName} to {targetEnvName}: {ex.Message}";
            }

            return response;
        }

        /// <summary>
        /// Deletes a setting based on the Id and the environment
        /// </summary>
        /// <param name="id">The key</param>
        /// <param name="env">The environment code</param>
        /// <returns>A response</returns>
        public UpdateResponse DeleteSetting(string id, char env)
        {
            UpdateResponse response = new();

            if (string.IsNullOrEmpty(id))
            {
                response.Message = "No Id supplied";
                return response;
            }

            string query = $"DELETE FROM {DatabaseSettingsConfig.SettingsTableName} " +
                $"WHERE Id = @id AND Env = @env";

            try
            {
                using SqlConnection connection = new(connectionString);
                using SqlCommand command = new(query, connection);
                command.Parameters.AddWithValue("id", id);
                command.Parameters.AddWithValue("env", env);
                connection.Open();
                int rows = command.ExecuteNonQuery();

                var environment = GetEnvironmentNameFromEnv(env);

                if (rows > 0)
                {
                    response.Success = true;
                    response.Message = $"Deleted {id} from {environment}";
                }
                else
                {
                    response.Success = false;
                    response.Message = $"Didn't delete as no rows found for {id} in {environment}";
                }
            }
            catch (SqlException ex)
            {
                response.Success = false;
                response.Message = $"Error updating {id} in Environment {env}: {ex.Message}";
            }

            return response;
        }

        internal static bool TryParseImportEntries(string json, out List<BulkImportEntry> entries, out List<string> errors, out bool repairedJson)
        {
            return TryParseImportEntries(json, wrapInPhCreative: false, out entries, out errors, out repairedJson, out bool _);
        }

        internal static bool TryParseImportEntries(string json, bool wrapInPhCreative, out List<BulkImportEntry> entries, out List<string> errors, out bool repairedJson, out bool wrappedInPhCreative)
        {
            entries = [];
            errors = [];
            wrappedInPhCreative = false;

            string preparedJson = PrepareImportJson(json);

            if (!TryRepairIncompleteJson(preparedJson, out string candidateJson, out repairedJson, out string? repairError))
            {
                errors.Add(repairError ?? "The JSON is invalid.");
                return false;
            }

            try
            {
                using JsonDocument document = JsonDocument.Parse(candidateJson);

                if (document.RootElement.ValueKind != JsonValueKind.Object)
                {
                    errors.Add("The JSON root must be an object.");
                    return false;
                }

                string? rootPrefix = null;

                if (wrapInPhCreative && !RootHasPhCreative(document.RootElement))
                {
                    rootPrefix = PhCreativeRootKey;
                    wrappedInPhCreative = true;
                }

                FlattenJsonObject(document.RootElement, rootPrefix, entries, errors);
            }
            catch (JsonException ex)
            {
                errors.Add($"The JSON is invalid: {ex.Message}");
            }

            return errors.Count == 0;
        }

        private const string PhCreativeRootKey = "PhCreative";

        private static bool RootHasPhCreative(JsonElement root)
        {
            foreach (JsonProperty property in root.EnumerateObject())
            {
                if (string.Equals(property.Name, PhCreativeRootKey, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Parses and flattens the JSON the same way <see cref="ImportSettings"/> would, but does not write anything
        /// to the database. Returns each flattened key with a masked preview of its value and whether a setting
        /// with that key already exists in the target environment.
        /// </summary>
        public BulkImportPreviewResponse PreviewImport(BulkImportRequest request)
        {
            BulkImportPreviewResponse response = new();

            if (string.IsNullOrWhiteSpace(request.Json))
            {
                response.Message = "No JSON content was supplied.";
                response.Errors.Add(response.Message);
                return response;
            }

            if (!TryParseImportEntries(request.Json, request.WrapInPhCreative, out List<BulkImportEntry> entries, out List<string> errors, out bool repairedJson, out bool wrappedInPhCreative))
            {
                response.Message = "The JSON could not be parsed.";
                response.Errors.AddRange(errors);
                return response;
            }

            response.RepairedJson = repairedJson;
            response.WrappedInPhCreative = wrappedInPhCreative;

            char environmentCode = GetEnvFromEnvironmentName(request.Environment);

            foreach (BulkImportEntry entry in entries)
            {
                bool exists = GetSetting(entry.Key, environmentCode) != null;

                response.Entries.Add(new BulkImportPreviewEntry
                {
                    Key = entry.Key,
                    ValuePreview = MaskValueForPreview(entry.Value),
                    ValueLength = entry.Value?.Length ?? 0,
                    AlreadyExists = exists
                });
            }

            int existingCount = response.Entries.Count(e => e.AlreadyExists);
            int newCount = response.Entries.Count - existingCount;

            response.Success = true;
            response.Message = $"Found {response.Entries.Count} key(s): {newCount} would be created, {existingCount} would be skipped (already exist).";

            return response;
        }

        /// <summary>
        /// Returns a masked preview of a value: shows the first and last few characters with the middle redacted.
        /// Short values are fully redacted to a fixed-width mask so a casual glance cannot read them.
        /// </summary>
        internal static string MaskValueForPreview(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            const int edge = 2;
            const string ellipsis = "…";

            if (value.Length <= edge * 2)
            {
                return new string('•', value.Length);
            }

            return string.Concat(value.AsSpan(0, edge), ellipsis, value.AsSpan(value.Length - edge, edge));
        }

        internal static string PrepareImportJson(string json)
        {
            string trimmed = json.Trim();

            if (string.IsNullOrWhiteSpace(trimmed))
            {
                return trimmed;
            }

            char first = trimmed[0];

            if (first == '{' || first == '[')
            {
                return trimmed;
            }

            if (first == '"')
            {
                return $"{{{trimmed}}}";
            }

            return trimmed;
        }

        internal static bool TryRepairIncompleteJson(string json, out string repairedJson, out bool changed, out string? error)
        {
            repairedJson = json.Trim();
            changed = false;
            error = null;

            if (string.IsNullOrWhiteSpace(repairedJson))
            {
                error = "No JSON content was supplied.";
                return false;
            }

            Stack<char> expectedClosers = new();
            bool inString = false;
            bool escaped = false;

            foreach (char current in repairedJson)
            {
                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                        continue;
                    }

                    if (current == '\\')
                    {
                        escaped = true;
                        continue;
                    }

                    if (current == '"')
                    {
                        inString = false;
                    }

                    continue;
                }

                switch (current)
                {
                    case '"':
                        inString = true;
                        break;
                    case '{':
                        expectedClosers.Push('}');
                        break;
                    case '[':
                        expectedClosers.Push(']');
                        break;
                    case '}':
                    case ']':
                        if (expectedClosers.Count == 0 || expectedClosers.Pop() != current)
                        {
                            error = "The JSON contains mismatched closing braces or brackets.";
                            return false;
                        }

                        break;
                }
            }

            if (inString)
            {
                error = "The JSON ends inside a string literal.";
                return false;
            }

            if (expectedClosers.Count == 0)
            {
                return true;
            }

            StringBuilder builder = new(repairedJson);

            while (expectedClosers.Count > 0)
            {
                builder.Append(expectedClosers.Pop());
            }

            repairedJson = builder.ToString();
            changed = true;
            return true;
        }

        private static void FlattenJsonObject(JsonElement element, string? prefix, List<BulkImportEntry> entries, List<string> errors)
        {
            foreach (JsonProperty property in element.EnumerateObject())
            {
                string key = string.IsNullOrEmpty(prefix) ? property.Name : $"{prefix}:{property.Name}";

                switch (property.Value.ValueKind)
                {
                    case JsonValueKind.Object:
                        FlattenJsonObject(property.Value, key, entries, errors);
                        break;
                    case JsonValueKind.Array:
                        errors.Add($"Arrays are not supported for key '{key}'.");
                        break;
                    case JsonValueKind.Null:
                    case JsonValueKind.Undefined:
                        errors.Add($"Null values are not supported for key '{key}'.");
                        break;
                    case JsonValueKind.String:
                        entries.Add(new BulkImportEntry(key, property.Value.GetString() ?? string.Empty));
                        break;
                    case JsonValueKind.Number:
                        entries.Add(new BulkImportEntry(key, property.Value.ToString()));
                        break;
                    case JsonValueKind.True:
                    case JsonValueKind.False:
                        entries.Add(new BulkImportEntry(key, property.Value.GetBoolean() ? "true" : "false"));
                        break;
                    default:
                        errors.Add($"Unsupported value type '{property.Value.ValueKind}' for key '{key}'.");
                        break;
                }
            }
        }

        private List<DatabaseSetting> ExecuteDatabaseSettingQuery(string query, char environment)
        {
            using SqlConnection connection = new(connectionString);
            using SqlCommand command = new(query, connection);
            command.Parameters.AddWithValue("env", environment);
            command.Parameters.AddWithValue("valueType", DatabaseSettingsConfig.ValueTypeText);
            connection.Open();

            using SqlDataReader reader = command.ExecuteReader();
            List<DatabaseSetting> settings = [];

            while (reader.Read())
            {
                DatabaseSetting setting = new(reader.GetString(0), reader.GetString(1));
                settings.Add(setting);
            }

            return settings;
        }

        private List<DatabaseSettingList> ExecuteDatabaseSettingListQuery(string query, char environment)
        {
            using SqlConnection connection = new(connectionString);
            using SqlCommand command = new(query, connection);
            command.Parameters.AddWithValue("env", environment);
            connection.Open();

            using SqlDataReader reader = command.ExecuteReader();
            List<DatabaseSettingList> settings = [];

            while (reader.Read())
            {
                DatabaseSettingList setting = new(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetDateTime(2),
                    reader.GetBoolean(3),
                    reader.GetString(4),
                    reader.IsDBNull(5) ? null : reader.GetString(5),
                    reader.IsDBNull(6) ? null : reader.GetString(6),
                    reader.IsDBNull(7) ? null : reader.GetInt64(7),
                    reader.IsDBNull(8) ? null : reader.GetString(8));
                settings.Add(setting);
            }

            return settings;
        }

        /// <summary>
        /// Gets whether the passed in key matches the current encryption key
        /// </summary>
        /// <param name="key">The key to check</param>
        /// <returns>True when they match; otherwise false</returns>
        public bool ValidateEncryptionKey(string key)
        {
            return key == this.encryptionKey;
        }

        private async Task<DatabaseFileSetting?> ReadFileSettingAsync(SqlDataReader reader, CancellationToken cancellationToken)
        {
            if (!await reader.ReadAsync(cancellationToken))
            {
                return null;
            }

            var encryptedContent = (byte[])reader["BinaryValue"];
            var content = encrypter.Decrypt(encryptedContent);
            var expectedHash = reader.GetString(6);
            var actualHash = GetSha256Hash(content);

            if (!string.Equals(expectedHash, actualHash, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"The decrypted file setting '{reader.GetString(0)}' did not match its stored SHA-256 hash.");
            }

            return new DatabaseFileSetting
            {
                Id = reader.GetString(0),
                Env = reader.GetString(1)[0],
                Content = content,
                FileName = reader.GetString(3),
                ContentType = reader.IsDBNull(4) ? null : reader.GetString(4),
                ContentLength = reader.GetInt64(5),
                Sha256Hash = expectedHash
            };
        }

        internal static string GetSha256Hash(byte[] content)
        {
            return Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();
        }

        /// <summary>
        /// Gets the environment code from the environment name - P for Production, D for Development, S for Staging A = for ALL when empty
        /// </summary>
        /// <param name="environment">The environment name</param>
        /// <returns></returns>
        private static char GetEnvFromEnvironmentName(string? environment)
        {
            var currentEnv = string.IsNullOrEmpty(environment) ? DatabaseSettingsConfig.EnvAllValue : environment[..1].ToUpperInvariant();
            return currentEnv[0];
        }

        /// <summary>
        /// Gets the environment name eg. Production from the env code eg. 'P'
        /// </summary>
        /// <param name="env">The single letter code</param>
        /// <returns>An environment name</returns>
        private static string GetEnvironmentNameFromEnv(char env)
        {
            return env switch
            {
                'P' => "Production",
                'A' => "Global",
                'S' => "Staging",
                'D' => "Development",
                _ => string.Empty,
            };
        }

        [GeneratedRegex(@"^[a-zA-Z0-9:]+$")]
        private static partial Regex ValidateKeyRegex();
    }
}
