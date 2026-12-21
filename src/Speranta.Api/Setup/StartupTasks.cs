using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Speranta.Api.Endpoints;
using Speranta.Infrastructure;
using Speranta.Infrastructure.Identity;

namespace Speranta.Api.Setup;

/// <summary>One entry of <c>Bootstrap:Admins</c>.</summary>
public sealed class BootstrapAdmin
{
    public string? Email { get; set; }

    /// <summary>Used only to create the account. An existing account's password is never changed.</summary>
    public string? Password { get; set; }

    public string? DisplayName { get; set; }
}

public static class StartupTasks
{
    /// <summary>
    /// Creates the roles, then makes sure everyone in <c>Bootstrap:Admins</c> is an admin. This
    /// is how the operators' own accounts exist: written by the server's configuration, which
    /// only someone with access to the server can change. Nothing is emailed.
    ///
    /// - An existing account gets the Admin role if it lacks it. Its password is left alone, so
    ///   it can be changed afterwards and a restart doesn't undo that.
    /// - A missing account is created with the configured password.
    /// - A missing account with no password configured is skipped (and logged).
    ///
    /// Everyone else becomes an admin through an invitation sent from the admin.
    /// </summary>
    public static async Task RunAsync(
        IServiceProvider services, IConfiguration configuration, ILogger logger)
    {
        await using var scope = services.CreateAsyncScope();
        var sp = scope.ServiceProvider;

        var roles = sp.GetRequiredService<RoleManager<AppRole>>();
        foreach (var role in AppRoles.All)
        {
            if (!await roles.RoleExistsAsync(role))
            {
                await roles.CreateAsync(new AppRole { Name = role });
            }
        }

        var admins = configuration.GetSection("Bootstrap:Admins").Get<BootstrapAdmin[]>() ?? [];
        if (admins.Length == 0)
        {
            return;
        }

        var users = sp.GetRequiredService<UserManager<AppUser>>();
        var db = sp.GetRequiredService<SperantaDbContext>();
        var now = sp.GetRequiredService<TimeProvider>().GetUtcNow();

        foreach (var entry in admins)
        {
            var email = entry.Email?.Trim();
            if (string.IsNullOrEmpty(email))
            {
                continue;
            }

            var user = await users.FindByEmailAsync(email);
            if (user is not null)
            {
                if (!await users.IsInRoleAsync(user, AppRoles.Admin))
                {
                    await users.AddToRoleAsync(user, AppRoles.Admin);
                    logger.LogInformation("Granted Admin to {Email}.", email);
                }

                continue;
            }

            if (string.IsNullOrEmpty(entry.Password))
            {
                logger.LogWarning(
                    "Bootstrap admin {Email} has no account and no password configured: not created.", email);
                continue;
            }

            var displayName = string.IsNullOrWhiteSpace(entry.DisplayName) ? null : entry.DisplayName.Trim();
            var (_, failed) = await AdminAccounts.MakeAdminAsync(users, email, displayName, entry.Password, now);
            if (failed is not null)
            {
                logger.LogError("Bootstrap admin {Email} could not be created: the password was refused.", email);
                continue;
            }

            // An invitation still open for the address has nothing left to do.
            var upper = email.ToUpperInvariant();
            await db.AdminInvites
                .Where(i => i.Email.ToUpper() == upper && i.AcceptedAt == null && i.ExpiresAt > now)
                .ExecuteUpdateAsync(i => i.SetProperty(x => x.ExpiresAt, now));

            logger.LogInformation("Created the admin account {Email} from Bootstrap:Admins.", email);
        }
    }
}
