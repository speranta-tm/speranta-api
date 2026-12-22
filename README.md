# speranta-api

API for the website of **Biserica Adventistă de Ziua a Șaptea Speranța Timișoara**
(sperantatm.adventist.ro). It replaces the WordPress site's forms and the few pieces
of content the church changes, and serves the admin.

- **Stack:** .NET 10 (ASP.NET Core minimal APIs) · SQLite · EF Core 10
- **Client:** [`speranta-web`](https://github.com/maze-33/speranta-web) (React + Vite)
- **Design:** [Figma](https://www.figma.com/design/NolJGaQ4AKE8Eqwc3ZXTaS)
- **Hosting:** the Adventist conference's Plesk server, in the church's subscription, stage and
  prod. Merge to `main` deploys stage; a GitHub Release `vX.Y.Z` deploys prod. How it works and how
  to operate it: [deploy/plesk/README.md](deploy/plesk/README.md).

## What it does

| Area | Public | Admin |
|---|---|---|
| Free books | `POST /forms/book-orders` | list, detail, status, delivery method, internal note, history |
| Kids' activities | `POST /forms/kids-signups` | list, detail, status, internal note |
| Contact | `POST /forms/contact` | list, detail, mark answered |
| Announcements | `GET /announcements`, `GET /announcements/{slug}` | drafts, scheduling, cover image, "show on home" |
| Schedule, kids' groups, phone | `GET /site` | `PUT /admin/schedule` |
| Monthly flyer | `GET /flyer` (redirects to the current PDF, counts downloads) | `POST /admin/flyer` |
| Books on/off and order | `GET /site` | `PATCH /admin/books/{id}`, `PUT /admin/books/order` |
| Admins | | invite by email (with a name), remove |
| Exports | | `GET /admin/book-orders.csv`, `GET /admin/kids-signups.csv` (Excel-ready) |
| Phone alerts | | `/admin/push/*` |

Page texts (the book descriptions, the kids' page, contact details) live in the web
client. The API holds only what an admin changes.

**Statuses** (as approved by the church): orders `New → Confirmed → Delivered | PickedUp`
or `Cancelled`; sign-ups `New → Contacted → Enrolled` or `Withdrawn`; messages
`New → Answered`. Enums travel and are stored as these names; the web client shows the
Romanian labels (Nou, Confirmat, Livrat, Ridicat, Anulat …).

Every submission is saved first, then announced by email to `Email:NotifyTo`
(speranta.azs.tm@gmail.com).

### Email that can't silently stop

The old WordPress site sent through WP Mail SMTP's Google sign-in, whose permission
expired every few days (an OAuth app left in Google's "Testing" mode): emails stopped
without a sign, the notifications from those days were lost, and someone had to test the
form daily. Here:

- **Gmail app password over SMTP**, not a sign-in permission: it does not expire, and stops
  only if the account password changes or 2-Step Verification is turned off.
- **A database outbox** (`outbox_emails`). The request only queues the email; a background
  sender delivers it. A refused send is retried (1, 5, 15, 30 min, then hourly, without
  end), so once the problem is fixed every missed notification arrives. Restarts lose nothing.
- **A sign-in check every 6 hours** (`Email:CheckIntervalHours`) without sending anything, so
  a dead password shows up even on a day with no orders.
- **The admin sees it.** `GET /admin/mail-status` drives a warning banner on every admin page
  (`Ok`, `Failing` since when and why, `NotConfigured`); `POST /admin/mail-status/check`
  checks now and sends what is waiting; `POST /admin/mail-status/test` sends a test email.
  Each submission carries `emailPending`, and its history gets "Email trimis la …" only once
  the email really went out.
- Nothing is lost either way: every submission is in the admin before any email is tried.
- **The church can fix it themselves.** The banner's "Cum rezolv?" walks through making a new
  app password and pasting it in the admin (`PUT /admin/mail-settings`). It is stored encrypted
  (ASP.NET Data Protection), overrides `Email:Password`, is checked at once, and everything
  waiting goes out. No server access needed.
- **Phone alerts (Web Push)** for admins who turn them on: every new order, sign-up and message,
  and "emailurile nu mai pleacă" when email breaks (once, then at most daily). Push does not go
  through Gmail, so it still arrives when email is what broke. The VAPID keys are made on first
  start and kept in the database.

**Spam:** each form carries a hidden `website` field (a honeypot, as on the old site): a
bot that fills it gets the same 200 and nothing is saved. Forms are also rate-limited per
IP (10 per 10 minutes by default). There is no CAPTCHA.

## Admin accounts

There is no public sign-up; `/auth/register` answers 404. Admins come from:

- **The `admins` command, on the server**, for any account we make ourselves (ours, or anyone's)
  without an invitation. It writes the account straight into the live database and takes effect
  at once; the API keeps running. Nothing is emailed, and there is no HTTP endpoint for it: only
  someone with access to the server can run it.

  ```bash
  echo 'parola' | dotnet run --project src/Speranta.Api -- admins add marc@example.com Marc
  dotnet run --project src/Speranta.Api -- admins list
  ```

  An address that already has an account gets the new password (and the Admin role). On the
  Plesk server: `speranta-admin <env> add …` (deploy/plesk/README.md), which hands the request to
  the running API through a folder (`AdminRequests:Path`; .NET can't start in that server's
  chrooted shell). Passwords can be changed afterwards in admin → Contul meu.
- **An invitation from the admin** (`POST /admin/admins/invites`): the person gets a link valid
  for 7 days, opens it in the web client (`/admin/invitatie?token=…`) and chooses a password.
  Only the token's SHA-256 is stored.
- **`Bootstrap:Admins`** in the configuration, for a fresh install: at each start, a listed
  account that doesn't exist is created with its `Password`; an existing one keeps its password.

Sign-in is ASP.NET Identity's bearer tokens under `/auth` (`login`, `refresh`,
`forgotPassword`, `resetPassword`). Passwords need 4 characters and nothing else.
Removing an admin deletes the account, and every admin request checks the account still
exists, so it takes effect at once rather than when their token expires.

## Running it

```bash
dotnet run --project src/Speranta.Api   # http://localhost:5280
```

The database is a SQLite file, `src/Speranta.Api/App_Data/speranta.db` in Development, created
and migrated on the first start. `GET /health` round-trips the database. The API's docs are at
`/docs` (locally and on stage: https://api-stage.sperantatm.adventist.ro/docs), its OpenAPI
document at `/openapi/v1.json`.

A fresh database starts with what the live site showed on 2026-11-08: the six books,
the service times, the two kids' groups and the kids' phone number.

## Configuration

| Key | Meaning |
|---|---|
| `ConnectionStrings:Sqlite` | required, e.g. `Data Source=/path/speranta.db` |
| `Database:BackupPath`, `Database:KeepDaily` | where the daily and pre-migration copies of the database go (default `App_Data/backups`), how many daily ones to keep (14) |
| `Email:Host`, `Port`, `User`, `Password` | SMTP. Defaults to Gmail with `NotifyTo` as the user; the password is a Gmail app password, here or saved from the admin |
| `Email:NotifyTo` | where new submissions are announced |
| `Email:WebUrl` | the web client's base URL, for links in emails |
| `Storage:Path` | folder for uploads (flyers, covers); relative to the content root |
| `DataProtection:KeyPath` | persist token keys, or every restart signs admins out |
| `Cors:Origins`, `Cors:OriginSuffixes` | browser origins allowed to call the API |
| `Bootstrap:Admins` | `Email`, `Password`, `DisplayName` per entry; see above |
| `RateLimits:*` | per-IP limits: global, auth, forms |
| `OpenApi:Public` | `true` serves `/openapi/v1.json` and `/docs` outside Development (stage sets it; prod doesn't) |

## The contract with the site

[`openapi/v1.json`](openapi/v1.json) is the API's OpenAPI document, committed. `speranta-web`
generates its TypeScript types from it (`bun run api:types` there), so it is the one description of
every endpoint, parameter and response the site and the admin rely on.

- **It is kept current by the tests.** `OpenApiContractTests` compares it with what the API serves;
  when they differ it rewrites the file and fails. Change an endpoint, run `dotnet test`, commit the
  new `openapi/v1.json`: the PR's diff then shows the contract change. CI fails a PR that forgot.
- **Every endpoint says what it returns.** Use `TypedResults`, with `Results<Ok<T>, NotFound, …>` as
  the lambda's return type when there is more than one outcome, never an untyped `Results.Ok(...)`;
  a file or a redirect adds `.Produces(...)`. A test refuses an endpoint that declares nothing.
- Every endpoint has a `.WithSummary("…")` and its area's tag (set on its group in `Program.cs`):
  `/docs` groups by the tags and shows the summaries.
- Non-nullable properties are `required` in the schema and nullable ones optional and `null`-able;
  numbers are documented as numbers (`Setup/OpenApiSetup.cs`).

## Database

Code-first EF Core migrations, committed under `src/Speranta.Infrastructure/Migrations`.
Change an entity, then:

```bash
dotnet dotnet-ef migrations add <Name> -p src/Speranta.Infrastructure -s src/Speranta.Api
```

Read what EF generated before committing; never edit a migration that has run anywhere.
The API applies pending migrations when it starts, after copying a database that already holds
data to `Database:BackupPath`. CI fails if the model has changes with no migration.

SQLite has no date type: every `DateTimeOffset` is stored as fixed-width UTC text
(`UtcTextConverter`), so comparisons and newest-first lists run in SQL and the table still reads
as dates. Admin search lowercases both sides in .NET (`SearchText`), because SQLite's `LIKE` folds
case only for a–z and would miss "Ștefan" for "ștefan". One writer at a time is plenty for this
site; the file is in WAL mode, so reads never wait for it.

## Tests

```bash
dotnet test
```

The integration tests host the real app against a real SQLite file in the temp folder, migrated
like production, and delete it at the end of the run.

## Layout

```
src/Speranta.Domain          entities and enums. No EF, no web.
src/Speranta.Infrastructure  DbContext, migrations, Identity types.
src/Speranta.Api             host, endpoints, mail, file storage.
tests/Speranta.Api.Tests     integration tests (real SQLite file) and a few unit tests.
deploy/plesk                 the launcher, deploy scripts and how the server is set up.
```
