using Microsoft.Data.Sqlite;

namespace Fiestack.Data;

public sealed class FiestackDb
{
    public string DatabasePath { get; }
    private readonly string _connectionString;

    public FiestackDb(string databasePath)
    {
        DatabasePath = Path.GetFullPath(databasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(DatabasePath)!);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Cache = SqliteCacheMode.Private,
            Pooling = false,
        }.ToString();
    }

    public SqliteConnection Open()
    {
        var conn = new SqliteConnection(_connectionString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL; PRAGMA busy_timeout = 5000;";
        cmd.ExecuteNonQuery();
        return conn;
    }

    public static string Now() => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

    public void EnsureCreated()
    {
        using var conn = Open();
        using var tx = conn.BeginTransaction();
        Exec(conn, tx, Schema);
        if (Scalar<long>(conn, tx, "SELECT COUNT(*) FROM categories") == 0) Seed.Run(conn, tx);
        Exec(conn, tx, "UPDATE festivals SET verification_status = $v WHERE verification_status LIKE 'Incomplete%' AND verification_status <> $v", ("$v", Fiestack.Domain.Verification.Incomplete));
        tx.Commit();
    }

    public static int Exec(SqliteConnection conn, SqliteTransaction? tx, string sql, params (string name, object? value)[] args)
    {
        using var cmd = Command(conn, tx, sql, args);
        return cmd.ExecuteNonQuery();
    }

    public static T Scalar<T>(SqliteConnection conn, SqliteTransaction? tx, string sql, params (string name, object? value)[] args)
    {
        using var cmd = Command(conn, tx, sql, args);
        var result = cmd.ExecuteScalar();
        if (result is null || result is DBNull) return default!;
        return (T)Convert.ChangeType(result, typeof(T));
    }

    public static SqliteCommand Command(SqliteConnection conn, SqliteTransaction? tx, string sql, params (string name, object? value)[] args)
    {
        var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = sql;
        foreach (var (name, value) in args) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    public const string Schema = """
        CREATE TABLE IF NOT EXISTS categories (
            category_id  INTEGER PRIMARY KEY AUTOINCREMENT,
            slug         TEXT    NOT NULL UNIQUE,
            name         TEXT    NOT NULL UNIQUE,
            description  TEXT    NOT NULL DEFAULT '',
            icon         TEXT    NOT NULL DEFAULT 'sparkles',
            sort_order   INTEGER NOT NULL DEFAULT 0,
            created_at   TEXT    NOT NULL,
            updated_at   TEXT    NOT NULL
        );

        CREATE TABLE IF NOT EXISTS regions (
            region_id   INTEGER PRIMARY KEY AUTOINCREMENT,
            name        TEXT    NOT NULL UNIQUE,
            sort_order  INTEGER NOT NULL DEFAULT 0,
            created_at  TEXT    NOT NULL,
            updated_at  TEXT    NOT NULL
        );

        CREATE TABLE IF NOT EXISTS festivals (
            festival_id          INTEGER PRIMARY KEY AUTOINCREMENT,
            category_id          INTEGER NOT NULL REFERENCES categories(category_id),
            region_id            INTEGER NOT NULL REFERENCES regions(region_id),
            name                 TEXT    NOT NULL,
            city_province        TEXT    NOT NULL,
            month_no             INTEGER NULL CHECK (month_no IS NULL OR month_no BETWEEN 1 AND 12),
            date_text            TEXT    NOT NULL,
            history              TEXT    NOT NULL DEFAULT '',
            highlights           TEXT    NOT NULL DEFAULT '',
            why_celebrated       TEXT    NOT NULL DEFAULT '',
            image_path           TEXT    NULL,
            source               TEXT    NOT NULL,
            verification_status  TEXT    NOT NULL DEFAULT 'Pending verification',
            sort_order           INTEGER NOT NULL DEFAULT 0,
            created_at           TEXT    NOT NULL,
            updated_at           TEXT    NOT NULL,
            UNIQUE (category_id, name)
        );
        CREATE INDEX IF NOT EXISTS ix_festivals_category ON festivals(category_id, sort_order);
        CREATE INDEX IF NOT EXISTS ix_festivals_region ON festivals(region_id);
        CREATE INDEX IF NOT EXISTS ix_festivals_month ON festivals(month_no);

        CREATE TABLE IF NOT EXISTS saved_festivals (
            saved_id     INTEGER PRIMARY KEY AUTOINCREMENT,
            visitor_id   TEXT    NOT NULL,
            festival_id  INTEGER NOT NULL REFERENCES festivals(festival_id) ON DELETE CASCADE,
            saved_at     TEXT    NOT NULL,
            created_at   TEXT    NOT NULL,
            updated_at   TEXT    NOT NULL,
            UNIQUE (visitor_id, festival_id)
        );
        CREATE INDEX IF NOT EXISTS ix_saved_visitor ON saved_festivals(visitor_id, saved_id);
        """;
}
