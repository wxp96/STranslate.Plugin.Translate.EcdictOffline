using Microsoft.Data.Sqlite;
using System.IO;

namespace STranslate.Plugin.Translate.EcdictOffline;

internal sealed record EcdictEntry(
    string Word,
    string Phonetic,
    string Definition,
    string Translation,
    int Collins,
    int Oxford,
    string Tag,
    string Exchange);

/// <summary>
/// 只读查询本地 ECDICT SQLite（stardict.db），不产生 WAL/SHM 文件，支持并发查询。
/// </summary>
internal static class EcdictRepository
{
    private const string SelectSql =
        """
        SELECT word, phonetic, definition, translation, collins, oxford, tag, exchange
        FROM stardict
        WHERE word = $word COLLATE NOCASE
        LIMIT 1;
        """;

    public static string ResolveDatabasePath(IPluginContext context, Settings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.DatabasePath))
            return settings.DatabasePath.Trim();

        return Path.Combine(context.MetaData.PluginCacheDirectoryPath, "stardict.db");
    }

    public static async Task<EcdictEntry?> QueryWordAsync(string dbPath, string word, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(dbPath) || !File.Exists(dbPath))
            return null;

        var connString = BuildReadOnlyConnectionString(dbPath);
        await using var connection = new SqliteConnection(connString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = SelectSql;
        command.Parameters.AddWithValue("$word", word);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return null;

        return new EcdictEntry(
            Word: ReadString(reader, 0),
            Phonetic: ReadString(reader, 1),
            Definition: ReadString(reader, 2),
            Translation: ReadString(reader, 3),
            Collins: ReadInt(reader, 4),
            Oxford: ReadInt(reader, 5),
            Tag: ReadString(reader, 6),
            Exchange: ReadString(reader, 7));
    }

    public static async Task<(bool Exists, long EntryCount, string? Error)> CheckDatabaseAsync(
        string dbPath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dbPath) || !File.Exists(dbPath))
            return (false, 0, null);

        try
        {
            var connString = BuildReadOnlyConnectionString(dbPath);
            await using var connection = new SqliteConnection(connString);
            await connection.OpenAsync(cancellationToken);

            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM stardict;";
            var countObj = await command.ExecuteScalarAsync(cancellationToken);
            var count = countObj is long l ? l : Convert.ToInt64(countObj);
            return (true, count, null);
        }
        catch (Exception ex)
        {
            return (true, 0, ex.Message);
        }
    }

    private static string BuildReadOnlyConnectionString(string dbPath)
    {
        return new SqliteConnectionStringBuilder
        {
            DataSource = dbPath,
            Mode = SqliteOpenMode.ReadOnly,
            Cache = SqliteCacheMode.Shared
        }.ToString();
    }

    private static string ReadString(SqliteDataReader reader, int ordinal)
        => reader.IsDBNull(ordinal) ? string.Empty : reader.GetString(ordinal);

    private static int ReadInt(SqliteDataReader reader, int ordinal)
    {
        if (reader.IsDBNull(ordinal))
            return 0;

        try
        {
            return reader.GetInt32(ordinal);
        }
        catch
        {
            return int.TryParse(reader.GetValue(ordinal)?.ToString(), out var parsed) ? parsed : 0;
        }
    }
}
