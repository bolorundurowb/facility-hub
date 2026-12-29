# Self-hosting Facility Hub

This guide is for running Facility Hub on your own machine or server with Docker Compose. The Compose file starts the application and a PostGIS database, keeps the database on an internal network, and stores data in named volumes.

For local development with the .NET SDK, see [Getting started](README.md#getting-started) in the README.

The application reads `STORAGE_PROVIDER` and `EMAIL_PROVIDER` when it starts. If a required setting for the active provider is missing, startup fails with a message naming that setting. Settings for unused providers are ignored.

## Requirements

- [Docker](https://docs.docker.com/get-docker/) with Compose
- A host port for the application. The default is `8080`.

You do not need the .NET SDK or Node.js on the host. Compose builds the application image, or you can pull a published image.

The Compose defaults store uploads on a local volume and write emails to the application log, so a first install does not need Cloudinary or Mailgun.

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

Merging a release into `master` publishes the application image to GitHub Container Registry and Docker Hub, creates a Git tag and publishes a GitHub release. You can run a versioned image from either registry instead of building locally. In `.env` set, for example:

```sh
FACILITY_HUB_IMAGE=ghcr.io/bolorundurowb/facility-hub:1.0.0
```

For Docker Hub, use `bolorundurowb/facility-hub:1.0.0` instead.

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
| `STORAGE_PROVIDER` | Optional | `local` (Compose default), `cloudinary` or `s3` |
| `LOCAL_STORAGE_PATH` | Required for local storage | Directory for uploaded files. Compose defaults to `/app/uploads`. |
| `CLOUDINARY_URL` | Required for Cloudinary | Cloudinary account URL |
| `S3_BUCKET`, `S3_ACCESS_KEY`, `S3_SECRET_KEY` | Required for S3 | Bucket and credentials |
| `S3_REGION` | Optional | S3 region. Defaults to `us-east-1`. |
| `S3_SERVICE_URL` | Optional | Custom S3 endpoint. Leave empty for AWS. |
| `S3_FORCE_PATH_STYLE` | Optional | Path-style S3 URLs. Defaults to true when `S3_SERVICE_URL` is set. |
| `EMAIL_PROVIDER` | Optional | `log` (Compose default), `mailgun` or `smtp` |
| `MAILGUN_DOMAIN`, `MAILGUN_API_KEY` | Required for Mailgun | Mailgun sending domain and API key |
| `SMTP_HOST` | Required for SMTP | SMTP server host name |
| `SMTP_PORT` | Optional | SMTP port. Defaults to `587`. |
| `SMTP_USERNAME`, `SMTP_PASSWORD` | Optional | SMTP credentials, if the server needs them |
| `SMTP_USE_SSL` | Optional | Use TLS for SMTP. Defaults to `true`. |
| `SENTRY_DSN` | Optional | Sentry project address. Leave empty to turn Sentry off. |
| `TOKEN_ISSUER` | Optional | Issuer written into login tokens. Defaults to `facilityhub.africa`. |
| `TOKEN_AUDIENCE` | Optional | Audience written into login tokens. Defaults to `facilityhub.africa`. |
| `HTTP_PORT` | Optional | Host port published by the application. Defaults to `8080`. |
| `FACILITY_HUB_IMAGE` | Optional | Image to run. Defaults to `facility-hub:local`. |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | Optional | Set to `true` when a reverse proxy terminates HTTPS in front of the container. |

Compose builds `DATABASE_URL` from the `POSTGRES_*` values and points it at the `db` service. You do not set `DATABASE_URL` in the root `.env` file.

The application refuses to start if a required setting is missing or malformed, and prints the reason.

Local development still uses `src/FacilityHub/.env`. That file needs `DATABASE_URL` because the database is not started by Compose.

## File storage

| `STORAGE_PROVIDER` | Use it for |
| --- | --- |
| `local` | Files on the Compose uploads volume. Downloads go through the application, so the same sign-in and facility or issue access rules apply. |
| `cloudinary` | The Cloudinary integration. Set `CLOUDINARY_URL`. |
| `s3` | AWS S3 or an S3-compatible store such as MinIO, Cloudflare R2, DigitalOcean Spaces or Backblaze B2. |

### Local filesystem

| Variable | Purpose |
| --- | --- |
| `LOCAL_STORAGE_PATH` | Directory that holds the uploaded files. The process must be able to write to it. |

Do not publish this directory as static files. A signed-in owner or manager downloads a facility file from `/api/facilities/{id}/documents/{id}/content`. People who can see an issue download its files from `/api/issues/{id}/documents/{id}/content`. The application checks access first.

### Cloudinary

| Variable | Purpose |
| --- | --- |
| `CLOUDINARY_URL` | Cloudinary account URL, in the form `cloudinary://<key>:<secret>@<cloud-name>` |

### S3-compatible storage

| Variable | Purpose |
| --- | --- |
| `S3_BUCKET` | Bucket name |
| `S3_ACCESS_KEY` | Access key |
| `S3_SECRET_KEY` | Secret key |
| `S3_REGION` | Region. Defaults to `us-east-1`. Use the value your provider expects, such as `auto` for Cloudflare R2. |
| `S3_SERVICE_URL` | Custom endpoint. Leave it empty for AWS S3. |
| `S3_FORCE_PATH_STYLE` | `true` or `false`. Defaults to true when `S3_SERVICE_URL` is set. |

Keep the bucket private. Downloads go through the application in the same way as local files.

## Email

| `EMAIL_PROVIDER` | Use it for |
| --- | --- |
| `log` | Local evaluation and a first Compose install. Messages are written to the application log and are not sent. |
| `mailgun` | The Mailgun integration. Set `MAILGUN_DOMAIN` and `MAILGUN_API_KEY`. |
| `smtp` | Any SMTP server or relay |

`SERVICE_EMAIL` is the From address for every provider.

### Log-only

No extra settings are required beyond `SERVICE_EMAIL`. Use this when you need to copy invitation or password-reset links from the log, or to inspect issue-status emails.

### Mailgun

| Variable | Purpose |
| --- | --- |
| `MAILGUN_DOMAIN` | Mailgun sending domain |
| `MAILGUN_API_KEY` | Mailgun API key |

### SMTP

| Variable | Purpose |
| --- | --- |
| `SMTP_HOST` | Server host name |
| `SMTP_PORT` | Server port. Defaults to `587`. |
| `SMTP_USERNAME` | User name, if the server needs one |
| `SMTP_PASSWORD` | Password, if the server needs one |
| `SMTP_USE_SSL` | Use TLS. Defaults to `true`. |

Until email can send messages, invitation, password-reset and issue-status emails are not delivered. With `EMAIL_PROVIDER=log`, copy the links from `docker compose logs app`.

## First sign-up and the first facility

1. Open the application and choose to register.
2. Create an account with your name, email address and password. The password must be 8-20 characters long, contain letters and numbers, and must not contain spaces, special characters or emoji.
3. After you are signed in, open Facilities and create a facility with a name and address. You can also set a map location.
4. From the facility page you can add a tenant and invite owners or managers. The tenant can report an issue. Owners and managers can attach documents.

The first account is an ordinary user. Creating a facility makes that user its manager.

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

1. Back up the database and any local uploads. See [Back up and restore](#back-up-and-restore).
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

`docker compose down` stops the containers and keeps the named volumes. Do not add `-v` unless you intend to delete the database and local uploads.

## Back up and restore

The Compose volumes hold the database and, when storage is local, the uploaded files. If you use Cloudinary or S3, back up that store separately.

Create a database dump:

```sh
docker compose exec -T db pg_dump -U facilityhub -d facilityhub -Fc > facilityhub.dump
```

Use the `POSTGRES_USER` and `POSTGRES_DB` values from `.env` if you changed them.

Copy local uploads:

```sh
docker compose cp app:/app/uploads ./uploads-backup
```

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

Data remains in the `postgres-data` and `uploads-data` volumes. Starting Compose again reuses that data.
