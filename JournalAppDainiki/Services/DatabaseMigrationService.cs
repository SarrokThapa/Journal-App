using System.Data;
using System.Data.Common;
using JournalAppDainiki.Data.Database;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace JournalAppDainiki.Services
{
    public class DatabaseMigrationService
    {
        private static readonly TimeSpan DefaultEntryTime = new(9, 0, 0);
        private readonly AppDbContext _db;

        public DatabaseMigrationService(AppDbContext db)
        {
            _db = db;
        }

        public async Task ApplyAsync()
        {
            var connection = _db.Database.GetDbConnection();
            var shouldClose = connection.State != ConnectionState.Open;

            if (shouldClose)
            {
                await connection.OpenAsync();
            }

            try
            {
                if (!await TableExistsAsync(connection, "JournalEntries"))
                {
                    return;
                }

                var columns = await GetColumnsAsync(connection, "JournalEntries");
                var addedColumn = false;

                if (!columns.Contains("EntryDateTime"))
                {
                    await ExecuteNonQueryAsync(connection, "ALTER TABLE JournalEntries ADD COLUMN EntryDateTime TEXT");
                    addedColumn = true;
                }

                if (!columns.Contains("EntryDate"))
                {
                    await ExecuteNonQueryAsync(connection, "ALTER TABLE JournalEntries ADD COLUMN EntryDate TEXT");
                    addedColumn = true;
                }

                if (!columns.Contains("Date"))
                {
                    await ExecuteNonQueryAsync(connection, "ALTER TABLE JournalEntries ADD COLUMN \"Date\" TEXT");
                    addedColumn = true;
                }

                if (addedColumn)
                {
                    columns = await GetColumnsAsync(connection, "JournalEntries");
                }

                await DropUniqueDateIndexAsync(connection, "JournalEntries");
                await BackfillEntryDatesAsync(connection, columns);
                await RemoveDuplicateEntriesAsync(connection);
                await EnsureEntryDateUniqueIndexAsync(connection);
            }
            finally
            {
                if (shouldClose)
                {
                    await connection.CloseAsync();
                }
            }
        }

        private static async Task<bool> TableExistsAsync(DbConnection connection, string tableName)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT 1 FROM sqlite_master WHERE type='table' AND name=$name LIMIT 1";
            command.Parameters.Add(new SqliteParameter("$name", tableName));
            var result = await command.ExecuteScalarAsync();
            return result != null && result != DBNull.Value;
        }

        private static async Task<HashSet<string>> GetColumnsAsync(DbConnection connection, string tableName)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA table_info('{tableName}')";
            using var reader = await command.ExecuteReaderAsync();
            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            while (await reader.ReadAsync())
            {
                columns.Add(reader.GetString(reader.GetOrdinal("name")));
            }

            return columns;
        }

        private static async Task ExecuteNonQueryAsync(DbConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
        }

        private static async Task DropUniqueDateIndexAsync(DbConnection connection, string tableName)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA index_list('{tableName}')";
            using var reader = await command.ExecuteReaderAsync();
            var indexes = new List<(string Name, bool IsUnique)>();

            while (await reader.ReadAsync())
            {
                var name = reader.GetString(reader.GetOrdinal("name"));
                var isUnique = reader.GetInt32(reader.GetOrdinal("unique")) == 1;
                indexes.Add((name, isUnique));
            }

            foreach (var index in indexes.Where(index => index.IsUnique))
            {
                if (await IndexHasColumnAsync(connection, index.Name, "Date"))
                {
                    await ExecuteNonQueryAsync(connection, $"DROP INDEX IF EXISTS \"{index.Name}\"");
                }
            }
        }

        private static async Task<bool> IndexHasColumnAsync(DbConnection connection, string indexName, string columnName)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"PRAGMA index_info('{indexName}')";
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var name = reader.GetString(reader.GetOrdinal("name"));
                if (string.Equals(name, columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static async Task EnsureEntryDateUniqueIndexAsync(DbConnection connection)
        {
            await ExecuteNonQueryAsync(connection, "DROP INDEX IF EXISTS IX_JournalEntries_EntryDate");
            await ExecuteNonQueryAsync(connection,
                "CREATE UNIQUE INDEX IF NOT EXISTS IX_JournalEntries_EntryDate ON JournalEntries (EntryDate)");
        }

        private static async Task BackfillEntryDatesAsync(DbConnection connection, HashSet<string> columns)
        {
            if (!columns.Contains("EntryDateTime") || !columns.Contains("EntryDate"))
            {
                return;
            }

            var hasLegacyDate = columns.Contains("Date");
            var selectColumns = new List<string> { "Id", "CreatedAt", "EntryDateTime", "EntryDate" };
            if (hasLegacyDate)
            {
                selectColumns.Add("Date");
            }

            using var command = connection.CreateCommand();
            command.CommandText = $"SELECT {string.Join(", ", selectColumns)} FROM JournalEntries";
            using var reader = await command.ExecuteReaderAsync();
            var updates = new List<(int Id, DateTime EntryDateTime, DateTime EntryDate, DateTime? LegacyDate)>();

            while (await reader.ReadAsync())
            {
                var id = reader.GetInt32(reader.GetOrdinal("Id"));
                var existingEntryDateTime = TryReadDateTime(reader, "EntryDateTime");
                var existingEntryDate = TryReadDateTime(reader, "EntryDate");
                var createdAt = TryReadDateTime(reader, "CreatedAt");
                var legacyDate = hasLegacyDate ? TryReadDateTime(reader, "Date") : null;

                var resolvedEntryDateTime = existingEntryDateTime ?? ResolveLegacyEntryDateTime(legacyDate, createdAt);
                if (resolvedEntryDateTime == null)
                {
                    resolvedEntryDateTime = DateTime.Now;
                }

                var resolvedEntryDate = (existingEntryDate ?? resolvedEntryDateTime.Value).Date;
                var resolvedLegacyDate = legacyDate ?? resolvedEntryDate;
                var needsUpdate = existingEntryDateTime == null ||
                                  existingEntryDate == null ||
                                  existingEntryDate.Value.Date != resolvedEntryDateTime.Value.Date ||
                                  (hasLegacyDate && (legacyDate == null || legacyDate.Value.Date != resolvedEntryDate));

                if (needsUpdate)
                {
                    updates.Add((id, resolvedEntryDateTime.Value, resolvedEntryDate, resolvedLegacyDate));
                }
            }

            foreach (var update in updates)
            {
                using var updateCommand = connection.CreateCommand();
                var setClauses = new List<string>
                {
                    "EntryDateTime = $entryDateTime",
                    "EntryDate = $entryDate"
                };
                if (hasLegacyDate)
                {
                    setClauses.Add("\"Date\" = $legacyDate");
                }

                updateCommand.CommandText =
                    $"UPDATE JournalEntries SET {string.Join(", ", setClauses)} WHERE Id = $id";
                updateCommand.Parameters.Add(new SqliteParameter("$entryDateTime", update.EntryDateTime));
                updateCommand.Parameters.Add(new SqliteParameter("$entryDate", update.EntryDate));
                if (hasLegacyDate)
                {
                    updateCommand.Parameters.Add(new SqliteParameter("$legacyDate", update.LegacyDate));
                }
                updateCommand.Parameters.Add(new SqliteParameter("$id", update.Id));
                await updateCommand.ExecuteNonQueryAsync();
            }
        }

        private static async Task RemoveDuplicateEntriesAsync(DbConnection connection)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT Id, EntryDate, EntryDateTime, CreatedAt, UpdatedAt FROM JournalEntries";
            using var reader = await command.ExecuteReaderAsync();
            var entries = new List<EntryRow>();

            while (await reader.ReadAsync())
            {
                var id = reader.GetInt32(reader.GetOrdinal("Id"));
                var entryDate = TryReadDateTime(reader, "EntryDate") ?? DateTime.MinValue;
                var entryDateTime = TryReadDateTime(reader, "EntryDateTime");
                var createdAt = TryReadDateTime(reader, "CreatedAt");
                var updatedAt = TryReadDateTime(reader, "UpdatedAt");
                entries.Add(new EntryRow(id, entryDate.Date, entryDateTime, createdAt, updatedAt));
            }

            var duplicateIds = entries
                .GroupBy(entry => entry.EntryDate)
                .SelectMany(group => group
                    .OrderByDescending(entry => entry.UpdatedAt ?? entry.EntryDateTime ?? entry.CreatedAt ?? DateTime.MinValue)
                    .ThenByDescending(entry => entry.EntryDateTime ?? DateTime.MinValue)
                    .ThenByDescending(entry => entry.Id)
                    .Skip(1)
                    .Select(entry => entry.Id))
                .ToList();

            if (duplicateIds.Count == 0)
            {
                return;
            }

            await DeleteEntryTagsAsync(connection, duplicateIds);
            await DeleteEntriesAsync(connection, duplicateIds);
        }

        private static async Task DeleteEntryTagsAsync(DbConnection connection, List<int> entryIds)
        {
            var idList = string.Join(",", entryIds);
            await ExecuteNonQueryAsync(connection,
                $"DELETE FROM EntryTags WHERE JournalEntryId IN ({idList})");
        }

        private static async Task DeleteEntriesAsync(DbConnection connection, List<int> entryIds)
        {
            var idList = string.Join(",", entryIds);
            await ExecuteNonQueryAsync(connection,
                $"DELETE FROM JournalEntries WHERE Id IN ({idList})");
        }

        private static DateTime? ResolveLegacyEntryDateTime(DateTime? legacyDate, DateTime? createdAt)
        {
            if (!legacyDate.HasValue)
            {
                return createdAt;
            }

            var legacyValue = legacyDate.Value;
            if (legacyValue.TimeOfDay == TimeSpan.Zero)
            {
                if (createdAt.HasValue && createdAt.Value.Date == legacyValue.Date)
                {
                    return createdAt.Value;
                }

                return legacyValue.Date.Add(DefaultEntryTime);
            }

            return legacyValue;
        }

        private static DateTime? TryReadDateTime(DbDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            if (reader.IsDBNull(ordinal))
            {
                return null;
            }

            var value = reader.GetValue(ordinal);
            if (value is DateTime dateTime)
            {
                return dateTime;
            }

            var text = value.ToString();
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            return DateTime.TryParse(text, out var parsed) ? parsed : null;
        }

        private sealed record EntryRow(
            int Id,
            DateTime EntryDate,
            DateTime? EntryDateTime,
            DateTime? CreatedAt,
            DateTime? UpdatedAt);
    }
}
