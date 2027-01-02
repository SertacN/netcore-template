# netcore-template

**English** · [Türkçe](README.tr.md)

A .NET 11 Clean Architecture API you start new projects from. `api/` is ready to run;
`web/` is empty, because the frontend is chosen per project.

It is not an empty skeleton: it ships the parts every product ends up writing anyway (accounts, sessions, mail,
notifications, uploads, background work) and one example module, **Reminders**, which shows every rule of the template
in one place. Copy it for your first
module, or delete it.

## Contents

- [Features](#features)
- [Roadmap](#roadmap)
- [Quick start](#quick-start)
- [Commands](#commands)
    - [Migrations](#migrations)
- [Layout](#layout)
- [Errors](#errors)
- [Auth](#auth)
    - [Browsers](#browsers)
    - [Mobile apps](#mobile-apps)
    - [How the flows work](#how-the-flows-work)
- [Notifications](#notifications)
- [Reminders (the example module)](#reminders-the-example-module)
- [E-mail](#e-mail)
- [Uploads](#uploads)
- [Background work](#background-work)
- [Rate limits](#rate-limits)
- [Production](#production)
- [Monitoring](#monitoring)
- [Adding a module](#adding-a-module)
- [Make it yours](#make-it-yours)
- [License](#license)

## Features

🚧 = in progress, see the [Roadmap](#roadmap).

**Accounts and sessions**

- E-mail + password sign-up with required e-mail confirmation. Only the address and the
  password are required; name, surname and phone can be added later.
- Sign-in with Google and Apple (ID tokens verified offline against the providers' keys).
- Guest accounts: the app can start without sign-up. When the user signs in later, the
  guest's data moves into the account.
- JWT access tokens plus refresh tokens with **rotation and reuse detection**: a spent refresh
  token that comes back ends the whole session.
- Two transports: browsers get httpOnly cookies and never see a token; mobile apps get the
  tokens in the body.
- Password reset, profile and password change, suspend the account (until the next sign-in or
  until a date) and delete the account (30 days to change one's mind, then erased for good).

**Product features**

- Notifications over three channels: realtime (SignalR), push (FCM, Expo, or your own
  provider) and e-mail. Every delivery attempt is recorded.
- E-mail templates in the database, per language, editable from an admin API, with
  placeholder checks and a preview. System mails (confirmation, reset...) fall back to
  built-in texts.
- Image uploads, re-encoded to WebP (max 5 MB, max 2048 px).
- Soft delete with a trash: deleted rows wait 30 days, then go for good. Works for every
  `ISoftDeletable` entity without per-entity code.
- An example module, **Reminders**: paging and filtering, tags (many-to-many), soft delete
  and trash, and due reminders sent as notifications.

**Plumbing**

- Layered solution (Domain, Application, Infrastructure, Persistence, API) with the
  dependency rule enforced by architecture tests.
- Integration tests: the real API over HTTP on a throwaway PostgreSQL (Testcontainers),
  with only the mail server and the job queue replaced.
- A small in-house mediator (`ISender`), FluentValidation, ProblemDetails errors with stable
  codes.
- EF Core on PostgreSQL, Hangfire for retried jobs, `BackgroundService` loops for due work.
- Rate limiting per endpoint group, Serilog, OpenAPI + Scalar, health checks.
- Docker Compose for development (PostgreSQL + Mailpit) and for production behind Traefik,
  plus a GitHub Actions deploy workflow.
- Redis behind HybridCache (e-mail templates are cached), and OpenTelemetry: traces, metrics
  and logs. When the server runs a shared monitoring stack (Grafana, Prometheus, Loki, Tempo),
  the deploy joins it by itself; without one the API runs as before.

## Roadmap

- [x] Accounts and sessions: e-mail + password, Google / Apple, guests, suspend, delete
- [x] Notifications: realtime, push, e-mail
- [x] Reminders, the example module (with Settings, which turns e-mail notifications on)
- [x] E-mail templates admin API
- [x] Image uploads
- [x] CLI commands (`create-user`, `migrate`) and architecture tests
- [x] Docker for production and the deploy workflow
- [x] Redis cache and monitoring: OpenTelemetry to Grafana, Prometheus, Loki and Tempo
- [x] Integration tests on a real PostgreSQL (Testcontainers)
- [ ] Notification inbox: list, unread count, mark as read
- [ ] User management for admins: search, ban, change role
- [ ] Rename script

Released versions and their changes are on the Releases page.

## Quick start

Requirements: .NET 11 SDK (11.0.101 or later), Docker.

    docker compose -f docker-compose.dev.yml up -d     # PostgreSQL, Redis and Mailpit
    dotnet run --project api/Presentation/App.API      # or F5 in your IDE

In Development, migrations are applied on startup. Then open:

| Address                            | What                                         |
|------------------------------------|----------------------------------------------|
| http://localhost:5080/scalar       | API reference, try every endpoint here       |
| http://localhost:8025              | Mailpit: every mail the API sends lands here |
| http://localhost:5080/api/hangfire | Hangfire dashboard (admins only)             |

Create the first admin (it asks for the password, at least 8 characters):

    dotnet run --project api/Presentation/App.API -- create-user admin@example.com "Admin" "User"

`api/Presentation/App.API/App.API.http` holds ready-made requests for the mobile flow and the
token theft check; Rider and the JetBrains HTTP Client run them with one click.

## Commands

| Command                                                                                                                                                     | What it does                               |
|-------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------------------------------------|
| `docker compose -f docker-compose.dev.yml up -d`                                                                                                            | starts PostgreSQL, Redis and Mailpit       |
| `docker compose -f docker-compose.dev.yml --profile full up --build`                                                                                        | the API in Docker too, on :8080            |
| `docker compose -f docker-compose.dev.yml --profile observability up -d`                                                                                    | Grafana on :3001: traces, metrics, logs    |
| `dotnet test`                                                                                                                                               | builds and runs all tests (needs Docker)   |
| `dotnet ef migrations add <Name> --project api/Infrastructure/App.Persistence --startup-project api/Infrastructure/App.Persistence --output-dir Migrations` | a new migration                            |
| `dotnet ef migrations has-pending-model-changes --project api/Infrastructure/App.Persistence --startup-project api/Infrastructure/App.Persistence`          | does the model need a new migration?       |
| `dotnet App.API.dll migrate`                                                                                                                                | applies migrations (production, at deploy) |
| `dotnet App.API.dll create-user <email> <name> <surname> [admin\|user]`                                                                                     | creates a confirmed user                   |

Rider users get the pending-changes check as a shared run configuration: pick **EF: pending model changes?** in the run
menu (it lives in `.run/`).

### Migrations

- Edit an entity or a configuration, then add a migration. Comments, methods and anything in
  Application need none. Not sure? Run the pending-changes check.
- Name it after **what** changes, verb + object, PascalCase: `AddUserPhone`,
  `MakeUserNamesOptional`, `RenameReminderSentToTriggered`. No dates (the timestamp prefix is
  there), no `Update1`. One logical change per migration.
- **Read** the generated file before applying it: a rename can come out as drop + add.
- A committed migration is never edited; go back with a new one.

## Layout

    api/Core/App.Domain                    entities, enums, field limits
    api/Core/App.Application               use cases (Features/), interfaces, mediator, validation,
                                           notifications, e-mail templates
    api/Infrastructure/App.Infrastructure  JWT, password hashing, Google/Apple verification, file
                                           storage, images, Hangfire, SMTP, push providers
    api/Infrastructure/App.Persistence     EF Core, DbContext, configurations, repositories, migrations
    api/Presentation/App.API               controllers, auth, rate limits, SignalR, background services
    tests/App.ArchitectureTests            the layer rules, as tests
    tests/App.IntegrationTests             the API over HTTP on a throwaway PostgreSQL (Testcontainers)
    web/                                   empty: your frontend goes here

The dependency rule: Domain knows nothing, Application knows only Domain, Infrastructure and
Persistence implement Application's interfaces, the API wires everything together.

Inside `Features/`, one use case is one file: the request, its validator and its handler.
CRUD modules split them into `Commands/` and `Queries/` (Reminders, Settings, Emails). Auth,
made of flows rather than records, groups them by topic (`Registration/`, `Session/`,
`PasswordReset/`, `Profile/`, `Lifecycle/`, `Guests/`).

## Errors

Every error is RFC 9457 ProblemDetails with a stable `code` the client switches on:

    { "status": 404, "title": "Not Found", "code": "reminder_not_found", "traceId": "..." }
    { "status": 400, "code": "validation_error", "errors": { "title": ["..."] } }

Handlers throw `NotFoundException`, `BadRequestException`, `ConflictException`... with a code;
one exception handler turns them into the answer. Controllers never build error responses.

## Auth

### Browsers

    POST  /api/v1/auth/register              202, mails a confirmation link
    POST  /api/v1/auth/verify-email          confirms and signs in
    POST  /api/v1/auth/resend-verification   202
    POST  /api/v1/auth/login
    POST  /api/v1/auth/external              Google / Apple
    POST  /api/v1/auth/guest
    POST  /api/v1/auth/refresh               reads the refresh cookie
    POST  /api/v1/auth/logout
    POST  /api/v1/auth/forgot-password       202, always
    POST  /api/v1/auth/reset-password
    POST  /api/v1/auth/reactivate            ends a dated suspension early
    GET   /api/v1/auth/me
    PATCH /api/v1/auth/me                    name, surname, phone, password
    POST  /api/v1/auth/me/suspend            { until? }
    POST  /api/v1/auth/me/delete             { password } or { provider, idToken }

Tokens travel only as httpOnly cookies. `access_token` goes everywhere (`path=/`);
`refresh_token` goes only to `/api/v1/auth` (`path=/api/v1/auth`), so the browser's cookie
panel may not list it on other pages. A body never contains a token.

### Mobile apps

    POST  /api/v1/auth/mobile/{guest,verify-email,reactivate,login,external,refresh,logout}
    PATCH /api/v1/auth/mobile/me

These return `{ user, tokens: { accessToken, refreshToken } }`. Keep the refresh token in the
Keychain / Keystore and the access token in memory; send it as `Authorization: Bearer ...`.
`PATCH /me` returns `tokens: null` unless the password changed. Every other auth endpoint
returns no tokens and serves both clients.

### How the flows work

- **Sign-up** answers 202 and mails `{Frontend:BaseUrl}/verify-email?token=...`. That page posts
  the token to `verify-email`, which confirms the address and signs the user in. Unconfirmed
  accounts cannot sign in and are deleted after 7 days. Signing up again over an unconfirmed
  address is allowed: the earlier links stop working.
- **Sign-in** answers the same `invalid_credentials` (401), in the same time, for an unknown
  address and a wrong password. An unconfirmed address answers 403 `email_not_verified`, but
  only after the password was right.
- **Google / Apple:** `external` takes `{ provider: "google" | "apple", idToken }` from the
  provider's own SDK. A linked account signs in; a new address opens a confirmed account
  without a password; an existing confirmed account is linked. An unconfirmed account with the
  same address loses its password, so whoever set it cannot take the account over. Set the
  accepted client ids in `ExternalAuth:GoogleClientIds` / `ExternalAuth:AppleClientIds`.
- **Password reset** mails `/reset-password?token=...` and always answers 202. A reset signs
  out every device and kills the other reset links.
- **Suspend:** no `until` = until the next sign-in. A dated suspension blocks sign-in until the
  date; trying answers 403 `account_suspended` and mails `/reactivate-account?token=...`.
- **Delete:** the user confirms with the password (or a fresh Google / Apple ID token), every
  device signs out and a mail tells the date. Signing in within 30 days cancels it; after that
  the user, every row of theirs (database cascades) and their files are deleted.
- **Guests:** `guest` opens an account with no identity. On `login`, `verify-email` and
  `external`, the guest's data moves into the account (mobile apps send the guest's refresh
  token as `guestRefreshToken`; browsers send it as the cookie anyway). Each module moves its
  own rows through an `IGuestMerger`. Guests unseen for 180 days are deleted.
- **Refresh** rotates the token on every use. A token replayed within 10 seconds is treated as
  a race (a second tab); later, as theft: the whole session is revoked.

No open sign-ups wanted? Delete the `register` action and create users with `create-user`.

## Notifications

Features never call SignalR, push or SMTP directly. They call one interface:

    await notifier.NotifyAsync(new(userId, "reminder.due", title, body, sourceId: reminder.Id), ct);

`INotifier` stores a `Notification` row and queues one Hangfire job per channel:

| Channel  | When                              | How                                                   |
|----------|-----------------------------------|-------------------------------------------------------|
| Realtime | always                            | a SignalR event named after the type (`reminder.due`) |
| Push     | the user has registered devices   | every device, through its provider                    |
| E-mail   | the user turned it on in settings | the notification's text in the mail layout            |

Each channel is a `NotificationDelivery` row: `pending`, then `sent` (the service accepted it)
or `failed` (with the last error). Suspended accounts and accounts waiting for deletion get
nothing.

**Push devices.** Apps register their token at every start and remove it on sign-out:

    PUT    /api/v1/me/push-devices          { provider, token }
    DELETE /api/v1/me/push-devices/{id}

Providers: `fcm`, `expo`, and `log` (development: writes to the log). Another service (APNs,
OneSignal...) is one `IPushProvider` class in `Infrastructure/Push`.

Try the whole chain with `POST /api/v1/me/notifications/test`.

**Realtime from a client:**

    const conn = new signalR.HubConnectionBuilder()
      .withUrl('/api/hubs/app', { accessTokenFactory: () => token }) // browsers: cookies, no factory
      .withAutomaticReconnect().build();
    conn.on('reminder.due', n => console.log(n));
    await conn.start();

## Reminders (the example module)

    GET    /api/v1/reminders                 ?status=&tag=&page=&perPage=   (perPage max 100)
    GET    /api/v1/reminders/{id}
    POST   /api/v1/reminders                 201
    PATCH  /api/v1/reminders/{id}
    DELETE /api/v1/reminders/{id}            to the trash
    GET    /api/v1/reminders/trash
    POST   /api/v1/reminders/{id}/restore
    DELETE /api/v1/reminders/trash/{id}      gone for good

What it shows:

- **Ownership:** every query is scoped to the current user; someone else's id answers 404,
  never 403.
- **Paging and filtering** with a capped page size and a stable order.
- **Many-to-many:** tags are sent as names; unknown ones are created, `İstanbul` and
  `istanbul` are the same tag.
- **Soft delete and trash:** a deleted reminder shows `deletedAt` and `purgeAt`, can be
  restored until then, and is purged automatically after 30 days, image included.
- **Due work:** `DueReminderDispatcher` wakes every 30 seconds, claims due reminders in one
  `UPDATE ... FOR UPDATE SKIP LOCKED ... RETURNING` (safe with several API instances), marks
  them `Triggered` and hands each to a Hangfire job that sends the notification.

**Settings** is the one-to-one example (`User` ↔ `UserSettings`):

    GET /api/v1/me/settings
    PUT /api/v1/me/settings    { timeZone, language, emailNotifications }

`null` means "not chosen": the client uses the device's values. The row is created on the
first save. E-mail notifications are opt-in.

## E-mail

- **Language:** the client sends `Accept-Language`; the backend keeps no language list. A
  missing translation falls back to the parent language (`de-AT` → `de`), then to the default.
- **System templates** (confirmation, reset, reactivation, deletion) can be edited and
  translated from the admin API; "delete" only goes back to the built-in text.
- **Your own templates** (campaigns, announcements) are created from the same API.
- **Placeholders** like `{{name}}` and `{{link}}` are checked on save: an unknown or a missing
  required one cannot be saved. `{{name}}` falls back to the part of the address before `@`
  when the user has no name, so a mail never starts with "Hello ,".

Admin API (`/api/v1/admin/emails`): list templates and their variables, read / save / delete a
translation, preview with sample values, and send to a few users or addresses.

In development every mail lands in Mailpit.

## Uploads

    POST /api/v1/uploads/image     multipart/form-data, field "file"   201 { url }

The file is decoded, its orientation fixed, downsized to 2048 px and re-encoded as WebP. The
client's `Content-Type` and extension are not trusted: a file that does not decode as an image
answers `invalid_image`. The returned URL is saved into a field (e.g. `Reminder.ImageUrl`).
Files live in one folder per user, so deleting an account removes them in one go.
Uploads are served at `/api/uploads/*`, outside `/api/v1`, because those URLs are stored in
the database.

## Background work

Two tools, two jobs:

- **Hangfire** for work that must happen once and be retried: mails, push, file deletion.
  Implement `IBackgroundJob<TPayload>` and enqueue with `IJobQueue.Enqueue<TJob, TPayload>(payload)`
  after `SaveChangesAsync`. Three attempts on failure. Jobs must be safe to run twice.
- **A `BackgroundService` + `PeriodicTimer`** for "look every N minutes whether something is
  due": `DueReminderDispatcher` (30 s) and `PeriodicCleanup` (hourly: unconfirmed sign-ups,
  deletions that are due, stale guests, expired links, the trash). Register them with
  `AddHostedService`. They run in every API instance, so what they do must be safe to do twice.

## Rate limits

| Policy           | Limit        | Used by                                   |
|------------------|--------------|-------------------------------------------|
| `register`       | 5 / 15 min   | register                                  |
| `login`          | 10 / 15 min  | login, external, account delete           |
| `refresh`        | 100 / 15 min | refresh                                   |
| `account-emails` | 5 / 15 min   | resend verification, forgot password      |
| `mail-links`     | 20 / 15 min  | verify e-mail, reset password, reactivate |
| `guest`          | 10 / hour    | guest sessions                            |
| `uploads`        | 60 / 15 min  | image uploads                             |

Per client IP. `Proxy:Hops` says how many proxies stand in front of the API, so that it finds the
real address in `X-Forwarded-For`:

| Setup                               | `Proxy:Hops`  |
|-------------------------------------|---------------|
| No proxy                            | `0` (default) |
| Traefik                             | `1`           |
| Cloudflare (orange cloud) + Traefik | `2`           |

At `0` the forwarded headers are ignored. With `2`, Traefik must also trust
[Cloudflare's addresses](https://www.cloudflare.com/ips)
(`--entryPoints.<name>.forwardedHeaders.trustedIPs=...`), or every client looks like Cloudflare.
Never set it higher than the real number of proxies, and keep the API unreachable except through
them: otherwise clients can fake their address.

## Production

Assumes a Traefik instance on the server owning the external `traefik-net` network.

    cp .env.example .env    # DOMAIN, SERVICE_NAME, DB_*, JWT_*, SMTP_*, ExternalAuth -> real values
    sh scripts/compose.sh up -d --build
    sh scripts/compose.sh exec api dotnet App.API.dll migrate

`scripts/compose.sh` is `docker compose` plus one check: it joins the server's monitoring stack
when there is one (see [Monitoring](#monitoring)).

`.github/workflows/deploy.yml` does this on every push to `main` once the `DEPLOY_PATH`
variable and the `VPS_HOST`, `VPS_USER`, `VPS_SSH_KEY` secrets are set.

- Migrations run at deploy time with `migrate`, never at startup.
- Redis is a cache only: no disk, 128 MB, least recently used keys go first. Losing it loses
  no data.
- Back up the `uploads` volume as well as the database: uploaded files are not in the dump.
- Keep the runtime patched: rebuild the images when a .NET security release comes out.

## Monitoring

The API sends traces, metrics and logs over OpenTelemetry (OTLP) to the address in
`OpenTelemetry:Endpoint`. Empty: nothing is sent. Error responses carry the request's trace id
as `traceId`: paste it into Grafana to open that request's trace and logs.

**Development.** One container with Grafana, Prometheus, Loki, Tempo and a collector:

    docker compose -f docker-compose.dev.yml --profile observability up -d

Grafana: <http://localhost:3001>, dashboard **Apps → App overview**. The API sends to
`localhost:4317` by itself, from your IDE and from `--profile full` alike.

**Production.** One monitoring stack per server, shared by every app on it, like Traefik. It is
not part of this repository: set it up once per server, before or after the first deploy.

What the API expects from it:

|                         |                                                                                                                          |
|-------------------------|--------------------------------------------------------------------------------------------------------------------------|
| Docker network          | `monitoring-net`, created by the stack                                                                                   |
| Collector               | reachable as `otel-collector`, OTLP gRPC on port 4317                                                                    |
| Stores                  | traces, metrics (Prometheus with `--web.enable-otlp-receiver`) and logs behind the collector                             |
| Grafana datasource uids | `prometheus`, `loki`, `tempo`, for the dashboard in [`observability/app-overview.json`](observability/app-overview.json) |

Then, for each app on the server:

1. Give it its own name in `.env`: `SERVICE_NAME=shop`. Two apps with the same name look like
   one in Grafana.
2. Deploy, or run `sh scripts/compose.sh up -d` in the app's folder. The script sees
   `monitoring-net`, adds [`docker-compose.monitoring.yml`](docker-compose.monitoring.yml) and
   the API joins the network.
3. Within a minute or two the app appears in Grafana's `service` list.

Without the stack the deploy log says `no monitoring-net network` and the API runs as before.
Keep only Grafana public (through Traefik, with a login); the stores and the collector need no
published port. Logs still go to `logs/` as well, so nothing is lost while the stack is down.

## Adding a module

Copy `Features/Reminders` and its controller, rename, then:

1. Add the entity (Domain), its configuration and repository (Persistence).
2. Register the repository in `Persistence/DependencyInjection.cs`.
3. Every table with a `UserId` cascades on delete, or account deletion stops with a foreign
   key error. Guest data that should survive sign-in needs an `IGuestMerger`.
4. Add a migration, read it, apply it.

Handlers, validators and guest mergers are picked up automatically.

## Make it yours

- [ ] `scripts/rename.ps1 -Name YourProject` 🚧
- [ ] Change `name: app` and the `app_*` container / router names in the compose files
- [ ] Delete `Features/Reminders` and `Features/Settings` (with their controllers, entities,
  configurations and the dispatcher) or grow them into your first module
- [ ] Not needed? Remove SignalR (`Realtime/`), Hangfire (`BackgroundJobs/` + the
  `AddHangfire` lines), uploads, Google / Apple sign-in or guest accounts
- [ ] Put a frontend in `web/` (see [web/README.md](web/README.md))

## License

[MIT](LICENSE)
