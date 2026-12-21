using Microsoft.Extensions.Options;
using Speranta.Infrastructure;

namespace Speranta.Api.Setup;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Where copies of the database go. Relative paths are under the content root.</summary>
    public string BackupPath { get; set; } = "App_Data/backups";

    /// <summary>How many daily copies to keep. Copies taken before a migration are never deleted.</summary>
    public int KeepDaily { get; set; } = 14;

    public string FullBackupPath(IHostEnvironment env) =>
        Path.GetFullPath(Path.Combine(env.ContentRootPath, BackupPath));
}

public static class DatabaseBackups
{
    public const string DailyLabel = "daily";

    /// <summary>Migrates (copying the database aside first) before anything else touches it.</summary>
    public static async Task PrepareAsync(IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var path = sp.GetRequiredService<IOptions<DatabaseOptions>>().Value
            .FullBackupPath(sp.GetRequiredService<IHostEnvironment>());

        await SperantaDatabase.PrepareAsync(sp.GetRequiredService<SperantaDbContext>(), path);
    }
}

/// <summary>
/// One consistent copy of the database a day, the last <see cref="DatabaseOptions.KeepDaily"/>
/// kept. The file itself is never copied while the API runs: a copy taken mid-write can be
/// unreadable. The hosting's own backups pick these copies up.
/// </summary>
public sealed class DatabaseBackupService(
    IServiceScopeFactory scopes,
    IOptions<DatabaseOptions> options,
    IHostEnvironment env,
    ILogger<DatabaseBackupService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var directory = options.Value.FullBackupPath(env);

        while (!stoppingToken.IsCancellationRequested)
        {
            // Wait out what is left of the day since the newest copy, so restarts don't pile them up.
            var newest = Daily(directory).Select(File.GetLastWriteTimeUtc).DefaultIfEmpty(DateTime.MinValue).Max();
            var wait = newest + Interval - DateTime.UtcNow;
            if (wait > TimeSpan.Zero)
            {
                await Task.Delay(wait, stoppingToken);
            }

            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<SperantaDbContext>();
                var path = await SperantaDatabase.BackupAsync(db, directory, DatabaseBackups.DailyLabel, stoppingToken);
                logger.LogInformation("Database copied to {Path}.", path);

                foreach (var old in Daily(directory).OrderByDescending(f => f).Skip(Math.Max(1, options.Value.KeepDaily)))
                {
                    File.Delete(old);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Database backup failed; retrying in an hour.");
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }
    }

    private static IEnumerable<string> Daily(string directory) =>
        Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, $"speranta-*-{DatabaseBackups.DailyLabel}.db")
            : [];
}
