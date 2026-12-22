using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Speranta.Api.Contracts;
using Speranta.Api.Email;
using Speranta.Api.Endpoints;
using Speranta.Api.Setup;
using Speranta.Api.Push;
using Speranta.Api.Storage;
using Speranta.Infrastructure;
using Speranta.Infrastructure.Identity;

// `Speranta.Api admins …` manages admin accounts from the server and exits (Setup/AdminCommand.cs).
// Its words aren't configuration, so they are kept away from the builder.
var builder = WebApplication.CreateBuilder(AdminCommand.Matches(args) ? [] : args);

builder.Services.AddSperantaPersistence(builder.Configuration);
builder.Services.AddSperantaDataProtection(builder.Configuration);
builder.Services.AddSperantaIdentity();
builder.Services.AddSperantaOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<SperantaDbContext>();

// Enums travel as names ("Confirmed"), both ways. Numbers are still accepted.
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Injected rather than read inline, so tests control "now".
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddReverseProxySupport();
builder.Services.AddSperantaRateLimiting(builder.Configuration);
builder.Services.AddSperantaCors(builder.Configuration);

builder.Services.AddOptions<EmailOptions>().Bind(builder.Configuration.GetSection(EmailOptions.SectionName));
builder.Services.AddOptions<StorageOptions>().Bind(builder.Configuration.GetSection(StorageOptions.SectionName));
builder.Services.AddOptions<DatabaseOptions>().Bind(builder.Configuration.GetSection(DatabaseOptions.SectionName));

// A daily consistent copy of the SQLite file (Setup/DatabaseBackups.cs).
builder.Services.AddHostedService<DatabaseBackupService>();

// Admin accounts from the server, through the running API (Setup/AdminRequests.cs).
builder.Services.AddOptions<AdminRequestsOptions>().Bind(builder.Configuration.GetSection(AdminRequestsOptions.SectionName));
builder.Services.AddHostedService<AdminRequestService>();

// Mail is queued in the database and sent by a background service, so a visitor
// never waits on Gmail, and a refused or broken mailbox delays notifications
// instead of losing them: they are retried until they go through.
builder.Services.AddSingleton<MailKick>();
builder.Services.AddSingleton<MailCredentials>();
builder.Services.AddScoped<IMailOutbox, DbMailOutbox>();
builder.Services.AddSingleton<IMailTransport, SmtpMailTransport>();
builder.Services.AddScoped<MailDelivery>();
builder.Services.AddScoped<MailHealth>();
builder.Services.AddHostedService<MailSenderService>();
builder.Services.AddScoped<Notifications>();

// Transient, not scoped: MapIdentityApi resolves it once from the ROOT provider,
// which scope validation forbids for a scoped service in Development.
builder.Services.AddTransient<IEmailSender<AppUser>, IdentityEmailSender>();

// Phone alerts (Web Push), independent of Gmail.
builder.Services.AddSingleton<VapidKeys>();
builder.Services.AddSingleton<ChannelPushNotifier>();
builder.Services.AddSingleton<IPushNotifier>(sp => sp.GetRequiredService<ChannelPushNotifier>());
builder.Services.AddHostedService<PushSenderService>();

builder.Services.AddScoped<FileStorage>();
builder.Services.AddScoped<AdminInvites>();

var app = builder.Build();

if (AdminCommand.Matches(args))
{
    // The web host is built but never started: no port, no background services.
    Environment.ExitCode = await AdminCommand.RunAsync(app.Services, args, Console.In, Console.Out);
    return;
}

// The contract with the site (openapi/v1.json) and its docs page; not on prod (Setup/OpenApiSetup.cs).
app.MapSperantaOpenApi();

// Before the rate limiter, so per-IP partitions see the real client address.
app.UseForwardedHeaders();
app.UseForwardedPrefix();
app.UseCors(CorsSetup.PolicyName);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// /login, /refresh, /forgotPassword, /resetPassword, /manage/info. There is no
// public sign-up: /register answers 404 and admins arrive only by invitation.
// Middleware rather than an endpoint filter, because body binding runs before a
// filter and a malformed body would otherwise get a 400 that reveals the route.
app.Use((context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/auth/register", StringComparison.OrdinalIgnoreCase))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return Task.CompletedTask;
    }

    return next(context);
});

// Tags group the endpoints on /docs by area. An empty-prefix group carries a tag without
// changing a route.
var auth = app.MapGroup("/auth").RequireRateLimiting(RateLimitSetup.AuthPolicy).WithTags("Auth");
auth.MapIdentityApi<AppUser>().Add(endpoint =>
{
    // Identity's email-confirmation link: unused here (admins are created confirmed) and the one
    // untyped endpoint, so it stays out of the contract.
    if (endpoint is RouteEndpointBuilder { RoutePattern.RawText: { } route } && route.EndsWith("confirmEmail", StringComparison.Ordinal))
    {
        endpoint.Metadata.Add(new ExcludeFromDescriptionAttribute());
    }
});

var site = app.MapGroup("").WithTags("Site");
site.MapPublicContent();
site.MapBookPages();
app.MapGroup("").WithTags("Forms").MapForms();
app.MapGroup("").WithTags("Invitations").MapInviteAcceptance();

var admin = app.MapGroup("/admin").RequireAuthorization(IdentitySetup.AdminPolicy);

// A bearer token outlives the account it was issued for (up to an hour). Checking
// the account still exists makes removing an administrator take effect at once.
admin.AddEndpointFilter(async (context, next) =>
{
    var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<AppUser>>();
    return await users.GetUserAsync(context.HttpContext.User) is null
        ? Results.Unauthorized()
        : await next(context);
});

admin.MapGroup("").WithTags("Admin: account").MapAccount();
admin.MapGroup("").WithTags("Admin: submissions").MapAdminSubmissions();
admin.MapGroup("").WithTags("Admin: content").MapAdminContent();
admin.MapGroup("").WithTags("Admin: administrators").MapAdmins();
admin.MapGroup("").WithTags("Admin: email").MapAdminMail();
admin.MapGroup("").WithTags("Admin: alerts").MapAdminPush();
admin.MapGroup("").WithTags("Admin: exports").MapAdminExports();
admin.MapGroup("").WithTags("Admin: books").MapAdminBookEditor();

app.MapGet("/", () => TypedResults.Ok(new ServiceInfo("speranta-api", "ok", "/health")))
    .WithTags("Service")
    .WithSummary("What answers here, and where its health check is.")
    .AllowAnonymous()
    .DisableRateLimiting();

// Round-trips the database, so green means the API can actually serve.
app.MapHealthChecks("/health").DisableRateLimiting();

// Migrations run here, at startup, before anything reads the database. A database that
// already holds data is copied aside first.
await DatabaseBackups.PrepareAsync(app.Services);
await StartupTasks.RunAsync(app.Services, app.Configuration, app.Logger);
await MailCredentials.LoadAsync(app.Services, app.Logger);
await VapidKeys.LoadAsync(app.Services, app.Logger);

app.Run();

/// <summary>Marker so the integration tests can host this app in-process.</summary>
public partial class Program;
