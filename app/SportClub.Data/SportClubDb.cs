using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SportClub.Data;

/// <summary>
/// Фабрика контекстів. Кожна операція сервісу створює короткоживучий контекст
/// (одиниця роботи) і звільняє його одразу після виконання.
/// </summary>
public sealed class SportClubDb
{
    public const string EnvVariable = "SPORTCLUB_DB";
    public const string DefaultConnectionString =
        @"Server=.\SQLEXPRESS;Database=SportClubKR;Integrated Security=True;TrustServerCertificate=True";

    private readonly DbContextOptions<SportClubContext> _options;

    public SportClubDb(string connectionString)
    {
        ConnectionString = connectionString;
        _options = new DbContextOptionsBuilder<SportClubContext>()
            .UseSqlServer(connectionString, sql => sql.CommandTimeout(30))
            .Options;
    }

    public string ConnectionString { get; }

    public SportClubContext Create() => new(_options);

    /// <summary>
    /// Рядок підключення: змінна середовища SPORTCLUB_DB →
    /// appsettings.json (ConnectionStrings:SportClub) поруч із застосунком → значення за замовчуванням.
    /// </summary>
    public static string ResolveConnectionString(string? baseDirectory = null)
    {
        var env = Environment.GetEnvironmentVariable(EnvVariable);
        if (!string.IsNullOrWhiteSpace(env)) return env;

        var file = Path.Combine(baseDirectory ?? AppContext.BaseDirectory, "appsettings.json");
        if (File.Exists(file))
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(file));
            if (doc.RootElement.TryGetProperty("ConnectionStrings", out var cs) &&
                cs.TryGetProperty("SportClub", out var value) &&
                value.GetString() is { Length: > 0 } s)
                return s;
        }
        return DefaultConnectionString;
    }
}
