using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Speranta.Api.Endpoints;
using Speranta.Infrastructure;
using Speranta.Infrastructure.Identity;

namespace Speranta.Api.Setup;

/// <summary>
/// <c>Speranta.Api admins …</c>: manage admin accounts straight in the database, from the
/// server, while the API keeps running. Nothing is emailed and there is no HTTP endpoint for
/// it: only someone with access to the server can run it. On the Plesk server it runs through
/// <c>~/speranta-api/bin/speranta-admin</c> (deploy/plesk/README.md).
///
///   admins add &lt;email&gt; [display name]    the password is read from the first line of stdin
///   admins list
/// </summary>
public static class AdminCommand
{
    public static bool Matches(string[] args) => args.Length > 0 && args[0] == "admins";

    public static async Task<int> RunAsync(IServiceProvider services, string[] args, TextReader stdin, TextWriter stdout)
    {
        await using var scope = services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var users = sp.GetRequiredService<UserManager<AppUser>>();

        switch (args.Length > 1 ? args[1] : "")
        {
            case "list":
                foreach (var u in (await users.GetUsersInRoleAsync(AppRoles.Admin)).OrderBy(u => u.Email))
                {
                    await stdout.WriteLineAsync($"{u.Email}\t{u.DisplayName}");
                }

                return 0;

            case "add" when args.Length >= 3:
                var email = args[2].Trim();
                if (!MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
                {
                    await stdout.WriteLineAsync($"Not an email address: {email}");
                    return 2;
                }

                var password = (await stdin.ReadLineAsync())?.TrimEnd('\r');
                if (string.IsNullOrEmpty(password))
                {
                    await stdout.WriteLineAsync("Give the password on the first line of stdin.");
                    return 2;
                }

                var displayName = args.Length > 3 ? string.Join(' ', args[3..]).Trim() : null;
                if (displayName?.Length > 100)
                {
                    await stdout.WriteLineAsync("The display name is longer than 100 characters.");
                    return 2;
                }

                var existed = await users.FindByEmailAsync(email) is not null;
                var now = sp.GetRequiredService<TimeProvider>().GetUtcNow();
                var (_, errors) = await AdminAccounts.MakeAdminAsync(
                    users, email, string.IsNullOrEmpty(displayName) ? null : displayName, password, now);
                if (errors.Count > 0)
                {
                    await stdout.WriteLineAsync(string.Join(Environment.NewLine, errors));
                    return 1;
                }

                await AdminAccounts.WithdrawInvitesAsync(sp.GetRequiredService<SperantaDbContext>(), email, now);
                await stdout.WriteLineAsync(existed
                    ? $"{email} is an admin; its password was changed."
                    : $"{email} is now an admin.");
                return 0;

            default:
                await stdout.WriteLineAsync("usage: admins add <email> [display name]   (password on stdin)\n       admins list");
                return 2;
        }
    }
}
