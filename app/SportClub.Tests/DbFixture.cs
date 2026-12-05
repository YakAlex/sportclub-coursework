using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using SportClub.Core;
using SportClub.Data;

namespace SportClub.Tests;

/// <summary>
/// Створює окрему тестову БД SportClubKR_Test тими самими скриптами, що й робочу
/// (01_create_db.sql, 02_objects.sql, 03_fill_db.sql), і надає сервіси з фіксованим часом 05.12.2026 08:30.
/// </summary>
public sealed class DbFixture
{
    public const string DbName = "SportClubKR_Test";
    public static readonly DateTime Now = new(2026, 12, 5, 8, 30, 0);

    public string ConnectionString { get; }
    public FixedClock Clock { get; } = new(Now);
    public SportClubServices S { get; }

    public DbFixture()
    {
        var server = Environment.GetEnvironmentVariable("SPORTCLUB_TEST_SERVER") ?? @".\SQLEXPRESS";
        var master = $"Server={server};Database=master;Integrated Security=True;TrustServerCertificate=True";
        var dbDir = FindDbDir();
        foreach (var file in new[] { "01_create_db.sql", "02_objects.sql", "03_fill_db.sql" })
            RunScript(master, File.ReadAllText(Path.Combine(dbDir, file)).Replace("SportClubKR", DbName));
        ConnectionString = $"Server={server};Database={DbName};Integrated Security=True;TrustServerCertificate=True";
        S = new SportClubServices(new SportClubDb(ConnectionString), Clock);
    }

    private static string FindDbDir()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            var candidate = Path.Combine(d.FullName, "db", "01_create_db.sql");
            if (File.Exists(candidate)) return Path.GetDirectoryName(candidate)!;
        }
        throw new InvalidOperationException("Не знайдено каталог db зі скриптами БД.");
    }

    private static void RunScript(string cs, string sql)
    {
        using var conn = new SqlConnection(cs);
        conn.Open();
        foreach (var batch in Regex.Split(sql, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(batch)) continue;
            using var cmd = new SqlCommand(batch, conn) { CommandTimeout = 300 };
            cmd.ExecuteNonQuery();
        }
    }

    public T Scalar<T>(string sql)
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand(sql, conn);
        var v = cmd.ExecuteScalar();
        return v is DBNull or null ? default! : (T)Convert.ChangeType(v, Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T));
    }

    public void Exec(string sql)
    {
        using var conn = new SqlConnection(ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand(sql, conn);
        cmd.ExecuteNonQuery();
    }

    private static int _phone = 100;
    /// <summary>Унікальний телефон для тестових записів.</summary>
    public static string NewPhone() => "+38099" + Interlocked.Increment(ref _phone).ToString("0000000");
}

[CollectionDefinition("db")]
public sealed class DbCollection : ICollectionFixture<DbFixture>;
