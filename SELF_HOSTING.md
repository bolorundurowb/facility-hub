# Self-hosting Facility Hub

This guide is for running Facility Hub on your own machine or server with Docker Compose. The Compose file starts the application and a PostGIS database, keeps the database on an internal network, and stores data in a named volume.

For local development with the .NET SDK, see [Getting started](README.md#getting-started) in the README.

## Requirements

- [Docker](https://docs.docker.com/get-docker/) with Compose
- A host port for the application. The default is `8080`.
- Optional: Cloudinary and Mailgun accounts. See [Features that need hosted accounts](#features-that-need-hosted-accounts).

You do not need the .NET SDK or Node.js on the host. Compose builds the application image, or you can pull a published image.

## Install with Compose

1. Clone the repository and enter it:

```sh
git clone https://github.com/bolorundurowb/facility-hub.git
cd facility-hub
```

2. Copy the Compose settings file and edit `.env`:

```sh
cp .env.example .env
```

On Windows PowerShell:

```powershell
Copy-Item .env.example .env
```

3. Generate a `SECRET` of at least 32 characters and put it in `.env`.

Linux or macOS:

```sh
openssl rand -base64 48
```

Windows PowerShell:

```powershell
$bytes = New-Object byte[] 48
[System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
[Convert]::ToBase64String($bytes)
```

4. Set `POSTGRES_PASSWORD` to a strong password that does not contain `@`, `:`, `/` or `#`. Set `FRONTEND_URL` to the address people will open in a browser, and set `SERVICE_EMAIL` to the address emails should come from.

5. Start the stack. This builds the application image from the checkout:

```sh
docker compose up --build -d
```

6. Confirm that the application is healthy:

```sh
curl http://localhost:8080/health
```

A healthy instance returns `{"status":"healthy"}`. Then open `http://localhost:8080`.

The database is not published on a host port. Only the application publishes `HTTP_PORT`.

### Use a published image

After a release, you can run a versioned image from GitHub Container Registry instead of building locally. In `.env` set, for example:

```sh
FACILITY_HUB_IMAGE=ghcr.io/bolorundurowb/facility-hub:1.0.0
```

Then pull and start without rebuilding:

```sh
docker compose pull
docker compose up -d
```

Until the first image is published, keep the default `facility-hub:local` and build with `docker compose up --build -d`.

## Settings

| Variable | Required | Purpose |
| --- | --- | --- |
| `POSTGRES_USER` | Required | Database user created by the PostGIS container |
| `POSTGRES_PASSWORD` | Required | Password for that database user |
| `POSTGRES_DB` | Required | Database name created by the PostGIS container |
| `SECRET` | Required | Key used to sign login tokens. At least 32 characters. |
| `FRONTEND_URL` | Required | Public address of the web client. Used for links in emails and as the allowed browser origin. |
| `SERVICE_EMAIL` | Required | Address that emails are sent from |
| `CLOUDINARY_URL` | Optional | Cloudinary account URL for uploads. Leave empty to start without uploads. |
| `MAILGUN_DOMAIN` | Optional | Mailgun sending domain. Set with `MAILGUN_API_KEY`, or leave both empty. |
| `MAILGUN_API_KEY` | Optional | Mailgun API key. Set with `MAILGUN_DOMAIN`, or leave both empty. |
| `SENTRY_DSN` | Optional | Sentry project address. Leave empty to turn Sentry off. |
| `TOKEN_ISSUER` | Optional | Issuer written into login tokens. Defaults to `facilityhub.africa`. |
| `TOKEN_AUDIENCE` | Optional | Audience written into login tokens. Defaults to `facilityhub.africa`. |
| `HTTP_PORT` | Optional | Host port published by the application. Defaults to `8080`. |
| `FACILITY_HUB_IMAGE` | Optional | Image to run. Defaults to `facility-hub:local`. |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | Optional | Set to `true` when a reverse proxy terminates HTTPS in front of the container. |

Compose builds `DATABASE_URL` from the `POSTGRES_*` values and points it at the `db` service. You do not set `DATABASE_URL` in the root `.env` file.

The application refuses to start if a required setting is missing or malformed, and prints the reason.

Local development still uses `src/FacilityHub/.env`. That file needs `DATABASE_URL` because the database is not started by Compose.

## First sign-up and the first facility

1. Open the application and choose to register.
2. Create an account with your name, email address and password. The password must be 8-20 characters long, contain letters and numbers, and must not contain spaces, special characters or emoji.
3. After you are signed in, open Facilities and create a facility with a name and address. You can also set a map location.
4. From the facility page you can add a tenant and invite owners or managers. The tenant can report an issue. Owners and managers can attach documents.

The first account is an ordinary user. Creating a facility makes that user its manager.

## Features that need hosted accounts

Until [#90](https://github.com/bolorundurowb/facility-hub/issues/90) adds other storage and email providers, Cloudinary and Mailgun remain the defaults.

The application starts without those accounts. These features still work:

- Registering, signing in and managing your profile
- Creating and viewing facilities
- Setting a tenant and recording tenancy dates
- Reporting issues and moving them through validation, repair and closure

These features need the hosted accounts:

- **Cloudinary:** uploading facility documents and issue evidence. The upload fails if `CLOUDINARY_URL` is empty. Other facility and issue pages still load. Files already stored in Cloudinary stay in Cloudinary.
- **Mailgun:** invitation emails, password-reset emails and password-changed emails. The invitation or reset request is still recorded, but the message is not delivered if Mailgun is not configured. Password reset cannot be completed without that email. An invitation can still be claimed if the invited person already has the invitation ID and claim token.

Keep Cloudinary and Mailgun configured if you need those features.

## HTTPS in front of the container

The application container listens on HTTP only. For a public deployment, terminate HTTPS on a reverse proxy and forward requests to the published application port.

Set these values in `.env`:

```sh
FRONTEND_URL=https://facilityhub.example.com
ASPNETCORE_FORWARDEDHEADERS_ENABLED=true
```

Then restart Compose:

```sh
docker compose up -d
```

Worked examples:

- [Caddy](deploy/Caddyfile), which can obtain certificates automatically
- [nginx](deploy/nginx.conf), with forwarded headers

Both examples send `X-Forwarded-For`, `X-Forwarded-Proto` and `X-Forwarded-Host`. Enable forwarded headers only when a proxy is in front of the container.

## Confirm migrations and check health

The application applies outstanding database migrations when it starts. Watch the logs for:

```text
Applying database migrations...
Database migrations applied successfully.
```

If a migration fails, the application logs the error and `/health` stays unhealthy until the database is reachable and no migrations are pending.

```sh
curl http://localhost:8080/health
docker compose ps
```

## Logs

```sh
docker compose logs -f app
docker compose logs -f db
```

Startup configuration errors, migration results and request failures appear in the application logs.

## Upgrade

1. Back up the database. See [Back up and restore](#back-up-and-restore).
2. Fetch the new code, or set `FACILITY_HUB_IMAGE` to the new published tag.
3. Rebuild or pull, then start:

```sh
git pull
docker compose up --build -d
```

Or, with a published image:

```sh
docker compose pull
docker compose up -d
```

4. Confirm that migrations succeeded in the logs and that `/health` returns healthy.
5. Sign in and check that existing facilities, issues and documents are still present.

`docker compose down` stops the containers and keeps the named volume. Do not add `-v` unless you intend to delete the database.

## Back up and restore

Uploaded files currently live in Cloudinary, not in the Compose volume. Back up the Cloudinary account separately if you use uploads. The Compose volume holds the database.

Create a dump:

```sh
docker compose exec -T db pg_dump -U facilityhub -d facilityhub -Fc > facilityhub.dump
```

Use the `POSTGRES_USER` and `POSTGRES_DB` values from `.env` if you changed them.

Restore into a running database:

```sh
docker compose stop app
docker compose exec -T db pg_restore -U facilityhub -d facilityhub --clean --if-exists < facilityhub.dump
docker compose start app
```

On Windows PowerShell, write the dump with a binary redirect if needed:

```powershell
docker compose exec -T db pg_dump -U facilityhub -d facilityhub -Fc --file=/tmp/facilityhub.dump
docker compose cp db:/tmp/facilityhub.dump .\facilityhub.dump
```

Keep dump files private. They contain account and facility data.

## Stop the stack

```sh
docker compose down
```

Data remains in the `postgres-data` volume. Starting Compose again reuses that data.
