# Hosting on the conference's Plesk server

The API runs on the Romanian Adventist conference's Plesk server (`plesk.adventist.ro`), in the
church's own subscription `sperantatm.adventist.ro`, so it depends on no one's personal machine.
Everything below can be checked and done from the Plesk panel and an SSH key; nothing needs the
server's administrator.

| | stage | prod |
|---|---|---|
| URL | https://api-stage.sperantatm.adventist.ro | https://api.sperantatm.adventist.ro |
| Deployed by | every push to `main` (`ci.yml`, job `deploy stage`) | a GitHub Release `vX.Y.Z` from `main` (`release.yml`) |
| Plesk subdomain (Node.js app root) | `~/api-stage.sperantatm.adventist.ro` | `~/api.sperantatm.adventist.ro` |
| Releases, settings, data | `~/speranta-api/stage` | `~/speranta-api/prod` |

`~` is the subscription's home, `/var/www/vhosts/sperantatm.adventist.ro` (`/` in the SSH shell).

## How a request reaches the API

```
visitor → nginx → Apache + Passenger → app.js (Node.js) → Speranta.Api (.NET, 127.0.0.1:<random port>)
```

Plesk runs long-lived apps only as Node.js apps under Passenger. [`app.js`](app.js) is that app,
with no dependencies. On a request it finds the running API through `run/api.json` (pid + port),
starting it first if it isn't running, and passes the request through.

- **One API process per environment**, whatever Passenger does: starting is behind a lock
  (`run/start.lock`). Two would both send the queued emails.
- **The API outlives the launcher.** It runs in its own session, so when Passenger stops an idle
  launcher, the API and its background work (the email outbox, the daily database copy) go on.
- **The visitor's address** is the one nginx saw (Passenger's `!~passenger-client-address`); an
  `X-Forwarded-For` the visitor sends is dropped. The API trusts only loopback as a proxy and
  rate-limits by that address.
- After a server reboot or an Apache restart the API is not running until the first request
  starts it (a few seconds). A Plesk scheduled task fetches `/health` every 5 minutes so the
  email outbox never waits for a visitor.

The .NET build is **self-contained** for linux-x64: the server has no .NET installed and needs none.
The server is Debian 10 (glibc 2.28, ICU 63, OpenSSL 1.1.1); .NET 10 runs on it.

## The database

SQLite: one file, `data/speranta.db`, in WAL mode. The API applies migrations when it starts,
after copying the database aside (`data/backups/speranta-<time>-before-<migration>.db`). It also
makes a consistent copy every day (`…-daily.db`, the last 14 kept) with `VACUUM INTO`. **Never copy
`speranta.db` itself while the API runs**: a copy taken mid-write can be unreadable. Use the
copies in `data/backups`, which Plesk's own backups of the subscription include.

## How a deploy happens

GitHub Actions builds, then sends the release over SSH ([`ci-deploy.sh`](ci-deploy.sh)):

1. `upload <env> <id>`: the package (the publish output plus `deploy/`) into `incoming/`.
2. `activate <env> <id>`: unpacked into `releases/<id>`, then its [`deploy.sh`](deploy.sh) runs:
   it installs the release's `app.js` into the app root, writes `current`, stops the running API,
   restarts Passenger (`tmp/restart.txt`) and calls `/health` until it answers (the first call
   starts the new API, which migrates). If it never answers, `current` goes back to the release
   that was live before. The five newest releases are kept.

The deploy key is the environment secret `PLESK_DEPLOY_KEY` (environments `stage`: branch `main`
only; `prod`: tags `v*` only), so a pull request, from a fork or not, can't use it. On the server
its line in `~/.ssh/authorized_keys` is pinned to [`ssh-deploy`](ssh-deploy)
(`command="bash ~/speranta-api/bin/ssh-deploy",restrict`), which accepts those two commands and
nothing else. The server's host keys are pinned in [`known_hosts`](known_hosts).

Before a package is deployed, CI starts it exactly this way on a throwaway layout
([`smoke-test.sh`](smoke-test.sh)): Node runs `app.js`, which starts the API, which migrates an
empty database, and `/health` must answer through it; a second launcher must reuse the same API.

## On the server

```
~/speranta-api/
  bin/ssh-deploy                  the deploy key's forced command (copy of deploy/plesk/ssh-deploy)
  bin/speranta-admin              admin accounts in the live database (installed by every deploy)
  <env>/
    api.env                       settings (0600): KEY=VALUE, "{base}" = this folder
    current                       the live release's id
    releases/<id>/                the self-contained API + deploy/
    data/speranta.db              the database
    data/files/                   uploads (flyers, covers)
    data/dp-keys/                 ASP.NET Data Protection keys: tokens and the saved Gmail password
    data/backups/                 database copies
    run/api.json, run/api.log     the running API (pid, port, release) and its output
    run/admin-requests/           speranta-admin's requests, picked up by the running API
~/api[-stage].sperantatm.adventist.ro/
  app.js, speranta-env            the launcher and which environment it serves
  public/                         the document root, kept empty: nothing here is ever served as a file
  tmp/restart.txt                 touch it to restart the launcher
```

Settings that change without a deploy (CORS origins, the web URL for email links) are in `api.env`. After editing it, restart the API (below). The SMTP password is set
from the admin, not here.

## Operating

SSH: port 65432, user `speranta`. The shell is chrooted to the subscription and has few tools
(no `sleep`, `date`, `sort`, `find`, `ps`). `/` there is `~` above.

| To | Do |
|---|---|
| See the API's log | `tail -n 100 /speranta-api/prod/run/api.log` |
| Restart the API | `kill $(grep -o '"pid":[0-9]*' /speranta-api/prod/run/api.json \| grep -o '[0-9]*$')`; the next request starts it again |
| Roll back | `echo <older id> > /speranta-api/prod/current`, then restart as above (`ls -t /speranta-api/prod/releases`) |
| Undo a migration | keep it stopped (below), put the `before-<migration>` copy from `data/backups` in place of `speranta.db` (and delete `speranta.db-wal`, `-shm`), roll back the release |
| Add an admin without an invitation (at once, no restart) | `echo 'parola' \| /speranta-api/bin/speranta-admin prod add marc@example.com Marc` (the password on stdin, never in the command line: other users of the server can see command lines). An existing account gets the new password. List: `speranta-admin prod list` |
| Check it | `curl https://api.sperantatm.adventist.ro/health` |
| Keep it stopped (work on the database) | `touch /speranta-api/prod/maintenance`, then stop it as above: requests get 503 and nothing starts it until you `rm` the file |

## Setting it up from nothing

For a new environment or a new subscription, in the Plesk panel:

1. **Add Subdomain** `api` (or `api-stage`), document root `api.sperantatm.adventist.ro/public`.
   The DNS for `*.adventist.ro` already points at this server; Plesk issues the HTTPS certificate.
2. Its **Node.js** page: **Enable Node.js**. Application root = the subdomain folder (not
   `public`), startup file `app.js`. `deploy.sh` puts the real `app.js` there.
3. **Hosting Settings** of the main domain: SSH access `/bin/bash (chrooted)` (full shells are
   not allowed on this server).
4. **Scheduled Tasks**: *Fetch a URL* `https://api.sperantatm.adventist.ro/health` every 5 minutes.
   (A *Run a command* task can't contain `%`: cron reads it as a line break.)

Then over SSH: create `~/speranta-api/<env>/api.env` (copy the other environment's and change the
URLs), `~/speranta-api/bin/ssh-deploy` from this folder, and the deploy key's line in
`~/.ssh/authorized_keys` as above. A new key goes into the GitHub environments' `PLESK_DEPLOY_KEY`.
