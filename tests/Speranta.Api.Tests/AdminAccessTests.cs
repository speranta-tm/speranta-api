using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Speranta.Api.Setup;

namespace Speranta.Api.Tests;

public sealed partial class AdminAccessTests(AppFixture fixture) : AppTest(fixture)
{
    [Fact]
    public async Task There_is_no_public_sign_up()
    {
        var response = await App.CreateClient().PostAsJsonAsync("/auth/register",
            new { email = "x@speranta.test", password = SperantaAppFactory.Password });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var malformed = await App.CreateClient().PostAsJsonAsync("/auth/register", new { });
        Assert.Equal(HttpStatusCode.NotFound, malformed.StatusCode);
    }

    [Theory]
    [InlineData("/admin/dashboard")]
    [InlineData("/admin/book-orders")]
    [InlineData("/admin/admins")]
    public async Task The_admin_is_closed_to_anonymous_visitors(string path)
    {
        var response = await App.CreateClient().GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_invitation_becomes_an_admin_who_can_sign_in()
    {
        var marc = await App.AdminClientAsync();
        (await marc.PostAsJsonAsync("/admin/admins/invites", new { email = "voluntar@speranta.test" }))
            .EnsureSuccessStatusCode();

        var token = TokenFrom(Assert.Single(App.Outbox()).HtmlBody);
        var anon = App.CreateClient();

        var info = await anon.GetFromJsonAsync<JsonElement>($"/invites/{token}");
        Assert.Equal("voluntar@speranta.test", info.GetProperty("email").GetString());
        Assert.Equal("Marc", info.GetProperty("invitedBy").GetString());

        var tooShort = await anon.PostAsJsonAsync($"/invites/{token}/accept", new { password = "abc" });
        Assert.Equal(HttpStatusCode.BadRequest, tooShort.StatusCode);
        Assert.Contains("cel puțin 4 caractere", await tooShort.Content.ReadAsStringAsync());

        (await anon.PostAsJsonAsync($"/invites/{token}/accept",
            new { password = SperantaAppFactory.Password, displayName = "Voluntar" })).EnsureSuccessStatusCode();

        var volunteer = await App.SignInAsync("voluntar@speranta.test");
        var me = await volunteer.GetFromJsonAsync<JsonElement>("/admin/me");
        Assert.Equal("Voluntar", me.GetProperty("displayName").GetString());

        // Used once, then gone.
        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync($"/invites/{token}")).StatusCode);
    }

    [Fact]
    public async Task Four_characters_of_any_kind_are_a_valid_password()
    {
        var marc = await App.AdminClientAsync();
        (await marc.PostAsJsonAsync("/admin/admins/invites", new { email = "short@speranta.test" }))
            .EnsureSuccessStatusCode();
        var token = TokenFrom(Assert.Single(App.Outbox()).HtmlBody);
        var anon = App.CreateClient();

        // Digits only: no lowercase, uppercase or symbol is required.
        (await anon.PostAsJsonAsync($"/invites/{token}/accept", new { password = "1234" }))
            .EnsureSuccessStatusCode();

        var login = await anon.PostAsJsonAsync("/auth/login", new { email = "short@speranta.test", password = "1234" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task An_invitation_expires_after_seven_days()
    {
        var marc = await App.AdminClientAsync();
        await marc.PostAsJsonAsync("/admin/admins/invites", new { email = "late@speranta.test" });
        var token = TokenFrom(Assert.Single(App.Outbox()).HtmlBody);

        App.Clock.Advance(TimeSpan.FromDays(7) + TimeSpan.FromMinutes(1));

        var response = await App.CreateClient().PostAsJsonAsync($"/invites/{token}/accept",
            new { password = SperantaAppFactory.Password });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_second_invitation_replaces_the_first()
    {
        var marc = await App.AdminClientAsync();
        await marc.PostAsJsonAsync("/admin/admins/invites", new { email = "twice@speranta.test" });
        await marc.PostAsJsonAsync("/admin/admins/invites", new { email = "twice@speranta.test" });

        var first = TokenFrom(App.Outbox()[0].HtmlBody);
        var second = TokenFrom(App.Outbox()[1].HtmlBody);
        var anon = App.CreateClient();

        Assert.Equal(HttpStatusCode.NotFound, (await anon.GetAsync($"/invites/{first}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anon.GetAsync($"/invites/{second}")).StatusCode);

        var list = await marc.GetFromJsonAsync<JsonElement>("/admin/admins");
        Assert.Equal(1, list.GetProperty("invites").GetArrayLength());
    }

    [Fact]
    public async Task A_removed_admin_is_locked_out_at_once()
    {
        var marc = await App.AdminClientAsync();
        var other = await App.AdminClientAsync("other@speranta.test", "Other");

        var list = await marc.GetFromJsonAsync<JsonElement>("/admin/admins");
        var otherId = list.GetProperty("admins").EnumerateArray()
            .Single(a => a.GetProperty("email").GetString() == "other@speranta.test").GetProperty("id").GetString();

        (await marc.DeleteAsync($"/admin/admins/{otherId}")).EnsureSuccessStatusCode();

        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("/admin/dashboard")).StatusCode);
    }

    [Fact]
    public async Task Nobody_can_remove_themselves()
    {
        var marc = await App.AdminClientAsync();
        var me = await marc.GetFromJsonAsync<JsonElement>("/admin/me");

        var response = await marc.DeleteAsync($"/admin/admins/{me.GetProperty("id").GetString()}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Bootstrap_creates_a_listed_admin_with_its_password_and_emails_nothing()
    {
        var config = Bootstrap(("marc@speranta.test", "10lei", "Marc"));

        await StartupTasks.RunAsync(App.Services, config, NullLogger.Instance);
        await StartupTasks.RunAsync(App.Services, config, NullLogger.Instance);

        Assert.Empty(App.Outbox());
        var login = await App.CreateClient().PostAsJsonAsync("/auth/login", new { email = "marc@speranta.test", password = "10lei" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var marc = await App.AdminClientAsync();
        var admins = await marc.GetFromJsonAsync<JsonElement>("/admin/admins");
        Assert.Contains(admins.GetProperty("admins").EnumerateArray(),
            a => a.GetProperty("email").GetString() == "marc@speranta.test" && a.GetProperty("displayName").GetString() == "Marc");
    }

    [Fact]
    public async Task Bootstrap_never_changes_an_existing_password()
    {
        await StartupTasks.RunAsync(App.Services, Bootstrap(("marc@speranta.test", "10lei", null)), NullLogger.Instance);
        await StartupTasks.RunAsync(App.Services, Bootstrap(("marc@speranta.test", "altceva", null)), NullLogger.Instance);

        var anon = App.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await anon.PostAsJsonAsync("/auth/login",
            new { email = "marc@speranta.test", password = "10lei" })).StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, (await anon.PostAsJsonAsync("/auth/login",
            new { email = "marc@speranta.test", password = "altceva" })).StatusCode);
    }

    [Fact]
    public async Task Bootstrap_without_a_password_creates_nothing_and_sends_nothing()
    {
        await StartupTasks.RunAsync(App.Services, Bootstrap(("nobody@speranta.test", null, null)), NullLogger.Instance);

        Assert.Empty(App.Outbox());
        Assert.Null(App.Db(db => db.Users.FirstOrDefault(u => u.Email == "nobody@speranta.test")));
    }

    [Fact]
    public async Task Bootstrap_withdraws_an_open_invitation_for_the_account_it_creates()
    {
        var admin = await App.AdminClientAsync();
        (await admin.PostAsJsonAsync("/admin/admins/invites", new { email = "marc@speranta.test" })).EnsureSuccessStatusCode();
        var token = TokenFrom(Assert.Single(App.Outbox()).HtmlBody);

        await StartupTasks.RunAsync(App.Services, Bootstrap(("marc@speranta.test", "10lei", null)), NullLogger.Instance);

        Assert.Equal(HttpStatusCode.NotFound, (await App.CreateClient().GetAsync($"/invites/{token}")).StatusCode);
    }

    [Fact]
    public async Task The_admins_command_adds_an_admin_at_once_and_emails_nothing()
    {
        var (code, output) = await AdminCommandAsync("10lei", "admins", "add", "marc@speranta.test", "Marc", "G.");

        Assert.Equal(0, code);
        Assert.Contains("is now an admin", output);
        Assert.Empty(App.Outbox());
        Assert.Equal(HttpStatusCode.OK, (await App.CreateClient().PostAsJsonAsync("/auth/login",
            new { email = "marc@speranta.test", password = "10lei" })).StatusCode);

        var (_, list) = await AdminCommandAsync(null, "admins", "list");
        Assert.Contains("marc@speranta.test\tMarc G.", list);
    }

    [Fact]
    public async Task The_admins_command_sets_a_new_password_for_an_existing_account()
    {
        await AdminCommandAsync("10lei", "admins", "add", "marc@speranta.test");
        var (code, output) = await AdminCommandAsync("altceva", "admins", "add", "marc@speranta.test");

        Assert.Equal(0, code);
        Assert.Contains("password was changed", output);
        var anon = App.CreateClient();
        Assert.Equal(HttpStatusCode.OK, (await anon.PostAsJsonAsync("/auth/login",
            new { email = "marc@speranta.test", password = "altceva" })).StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, (await anon.PostAsJsonAsync("/auth/login",
            new { email = "marc@speranta.test", password = "10lei" })).StatusCode);
    }

    [Fact]
    public async Task The_admins_command_refuses_a_bad_address_or_password()
    {
        Assert.Equal(2, (await AdminCommandAsync("10lei", "admins", "add", "not-an-email")).Code);
        Assert.Equal(2, (await AdminCommandAsync(null, "admins", "add", "x@speranta.test")).Code);

        var (code, output) = await AdminCommandAsync("abc", "admins", "add", "x@speranta.test");
        Assert.Equal(1, code);
        Assert.Contains("cel puțin 4 caractere", output);
        Assert.Null(App.Db(db => db.Users.FirstOrDefault(u => u.Email == "x@speranta.test")));
    }

    [Fact]
    public async Task An_admin_request_file_adds_the_admin_and_leaves_no_password_on_disk()
    {
        var dir = Path.Combine(App.StoragePath, "admin-requests");
        Directory.CreateDirectory(dir);
        var service = new AdminRequestService(App.Services,
            Microsoft.Extensions.Options.Options.Create(new AdminRequestsOptions { Path = dir }),
            NullLogger<AdminRequestService>.Instance);

        var request = Path.Combine(dir, "r1.req");
        await File.WriteAllLinesAsync(request, ["add", "marc@speranta.test", "Marc", "10lei"]);
        await service.HandleAsync(request);

        Assert.False(File.Exists(request));
        var answer = await File.ReadAllTextAsync(Path.Combine(dir, "r1.out"));
        Assert.StartsWith("exit=0", answer);
        Assert.Contains("is now an admin", answer);
        Assert.DoesNotContain("10lei", answer);
        Assert.Equal(HttpStatusCode.OK, (await App.CreateClient().PostAsJsonAsync("/auth/login",
            new { email = "marc@speranta.test", password = "10lei" })).StatusCode);
    }

    private async Task<(int Code, string Output)> AdminCommandAsync(string? stdin, params string[] args)
    {
        var output = new StringWriter();
        var code = await AdminCommand.RunAsync(App.Services, args, new StringReader(stdin ?? ""), output);
        return (code, output.ToString());
    }

    private static IConfiguration Bootstrap(params (string Email, string? Password, string? Name)[] admins)
    {
        var values = new Dictionary<string, string?>();
        for (var i = 0; i < admins.Length; i++)
        {
            values[$"Bootstrap:Admins:{i}:Email"] = admins[i].Email;
            values[$"Bootstrap:Admins:{i}:Password"] = admins[i].Password;
            values[$"Bootstrap:Admins:{i}:DisplayName"] = admins[i].Name;
        }

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static string TokenFrom(string html) => Token().Match(html).Groups[1].Value;

    [GeneratedRegex("token=([A-Za-z0-9_-]+)")]
    private static partial Regex Token();
}
