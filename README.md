<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="src/FacilityHub/ClientApp/src/assets/logo/white-transparent.svg">
    <source media="(prefers-color-scheme: light)" srcset="src/FacilityHub/ClientApp/src/assets/logo/main-transparent.svg">
    <img alt="Facility Hub logo" src="src/FacilityHub/ClientApp/src/assets/logo/main-transparent.svg" width="120">
  </picture>
</p>

# Facility Hub

[![Build](https://github.com/bolorundurowb/facility-hub/actions/workflows/build.yaml/badge.svg)](https://github.com/bolorundurowb/facility-hub/actions/workflows/build.yaml)
[![Licence: AGPL-3.0](https://img.shields.io/badge/licence-AGPL--3.0-blue.svg)](LICENSE)

Facility Hub is a free and open-source web application for managing facilities. It gives owners, managers and tenants one place to keep track of properties, tenancies, documents and maintenance issues.

## Features

- **Facilities:** record the name, address and map location of each facility, correct those details later, and archive a facility that is no longer in use. You can search by name, address or role, or open the portfolio map to see the open issue count for each facility and identify facilities whose location still needs adding. Archived facilities keep their issues and documents, but they no longer appear in the default lists.
- **People:** invite owners, managers and tenants by email address. Owners can remove an owner or demote an owner to manager, and owners and managers can remove managers. A facility cannot be left without an owner. Owners and managers can view invitation history, resend pending invitations with a fresh seven-day link, or revoke them immediately.
- **Tenancies:** keep tenant contact details, tenancy periods and payment dates. Owners, managers and tenants receive automatic lease-expiry emails 30, 14 and 7 days before the current tenancy period ends.
- **Multi-unit facilities:** add units to a vacant top-level facility, using the building address and location by default. Building owners and managers inherit access to units, their documents, invitations and tenancies. Each unit can have its own owners, managers and tenant. Building-wide issues are visible in read-only form to current unit tenants; building and unit issues roll up for building administrators. Tenancies are assigned to individual units and buildings can be archived after their units are archived.
- **Planned maintenance:** owners and managers can create monthly, quarterly, annual or custom month-based schedules. Due occurrences create one issue automatically, which follows the standard repair workflow. Closing an issue advances the next due date; marking it as a duplicate skips that occurrence. Schedules can be paused, resumed or deleted without removing existing issues.
- **Issues:** let tenants, owners and managers report problems with a priority and category, including on vacant facilities, then follow each one through validation, repair, reopening and closure, with a log of every change and a comment thread for the tenant, owners and managers. Lists can be searched and filtered by status, facility and filed date. Emails tell the right people when an issue changes status. Owners and managers can record estimated and actual repair costs, link an invoice or receipt, and see total maintenance spend by currency on each facility.
- **Contractors:** keep a private directory of trusted repairers by trade and contact details, assign them when scheduling repairs, and archive old contacts. Each scheduled repair keeps its original contact details.
- **Documents:** attach files such as tenancy agreements and evidence of an issue.
- **Dashboard:** see totals, upcoming lease expiries, open issues by status and age, overdue issues, repaired issues awaiting closure, and average resolution time for the facilities and issues linked to your account.

On the facility details page, owners and managers can renew or end tenancies, set rent terms, record payments and review previous periods and ended tenancies.

## Technology

| Part | Built with |
| --- | --- |
| API | ASP.NET Core and Entity Framework Core |
| Web client | Angular and CoreUI |
| Database | PostgreSQL with the PostGIS extension |
| File storage | Cloudinary, local disk or S3-compatible storage |
| Email | Mailgun, SMTP or log-only |
| Scheduled jobs | Coravel |
| Error monitoring | Sentry (optional) |

## Getting started

### Requirements

- The [.NET SDK](https://dotnet.microsoft.com/download) for the target framework in [`facilityhub.csproj`](src/FacilityHub/facilityhub.csproj)
- A [Node.js](https://nodejs.org/) release supported by the Angular version in [`package.json`](src/FacilityHub/ClientApp/package.json). See the [Angular compatibility table](https://angular.dev/reference/versions).
- PostgreSQL with PostGIS, or [Docker](https://www.docker.com/) to run it in a container

### 1. Clone the repository

```sh
git clone https://github.com/bolorundurowb/facility-hub.git
cd facility-hub
```

### 2. Start a database

If you do not already have PostgreSQL with PostGIS, start it with Docker:

```sh
docker run --name facility-hub-db -e POSTGRES_USER=facilityhub -e POSTGRES_PASSWORD=facilityhub -e POSTGRES_DB=facilityhub -p 5432:5432 -d postgis/postgis:16-3.4
```

These credentials are for local development only.

### 3. Add your settings

Copy `src/FacilityHub/.env.example` to `src/FacilityHub/.env` and fill in the values. Git ignores the `.env` file, so your settings stay on your computer.

| Variable | Purpose | Example |
| --- | --- | --- |
| `DATABASE_URL` | PostgreSQL connection URL | `postgres://facilityhub:facilityhub@localhost:5432/facilityhub` |
| `SECRET` | Key used to sign login tokens. Use a random value of at least 32 characters. | |
| `FRONTEND_URL` | Address of the web client, used for links in emails and as the allowed browser origin for API requests | `https://localhost:44485` |
| `SERVICE_EMAIL` | Address that emails are sent from | `no-reply@example.com` |
| `STORAGE_PROVIDER` | File storage provider: `cloudinary` (default), `local` or `s3` | `cloudinary` |
| `CLOUDINARY_URL` | Cloudinary account URL. Required when storage is Cloudinary. | `cloudinary://<key>:<secret>@<cloud-name>` |
| `LOCAL_STORAGE_PATH` | Directory for uploaded files. Required when storage is local. | `/var/lib/facility-hub/uploads` |
| `S3_BUCKET` | Bucket name. Required when storage is S3. | `facility-hub` |
| `S3_REGION` | S3 region. Defaults to `us-east-1`. | `us-east-1` |
| `S3_ACCESS_KEY` | S3 access key. Required when storage is S3. | |
| `S3_SECRET_KEY` | S3 secret key. Required when storage is S3. | |
| `S3_SERVICE_URL` | Custom S3 endpoint for MinIO, Cloudflare R2, DigitalOcean Spaces or Backblaze B2. Leave empty for AWS. | `http://localhost:9000` |
| `S3_FORCE_PATH_STYLE` | Use path-style S3 URLs. Defaults to true when `S3_SERVICE_URL` is set. | `true` |
| `EMAIL_PROVIDER` | Email provider: `mailgun` (default), `smtp` or `log` | `mailgun` |
| `MAILGUN_DOMAIN` | Mailgun sending domain. Required when email is Mailgun. | `mg.example.com` |
| `MAILGUN_API_KEY` | Mailgun API key. Required when email is Mailgun. | |
| `SMTP_HOST` | SMTP server host name. Required when email is SMTP. | `localhost` |
| `SMTP_PORT` | SMTP server port. Defaults to `587`. | `587` |
| `SMTP_USERNAME` | SMTP user name, if the server needs one | |
| `SMTP_PASSWORD` | SMTP password, if the server needs one | |
| `SMTP_USE_SSL` | Use TLS for SMTP. Defaults to `true`. | `true` |
| `SENTRY_DSN` | Sentry project address. Leave it empty to turn Sentry off. | |
| `TOKEN_ISSUER` | Issuer written into login tokens. Defaults to `facilityhub.africa`. | `facilityhub.africa` |
| `TOKEN_AUDIENCE` | Audience written into login tokens. Defaults to `facilityhub.africa`. | `facilityhub.africa` |

The application checks the settings for the active storage and email providers when it starts, and stops with a message if any required value is missing.

Until storage is configured, document uploads fail. Until email is configured, invitation, password-reset and issue-status emails cannot be sent. For local evaluation you can set `STORAGE_PROVIDER=local` and `EMAIL_PROVIDER=log`. Log-only email writes each message to the application log instead of sending it.

Existing deployments that already set `CLOUDINARY_URL`, `MAILGUN_DOMAIN` and `MAILGUN_API_KEY` keep using Cloudinary and Mailgun.

Lease-expiry reminders run at application startup and daily at midnight UTC. Each recipient's delivery attempt is recorded before contacting the email provider to prevent duplicates after restarts. An unsuccessful delivery is logged and the next reminder point can still be sent.

See [SELF_HOSTING.md](SELF_HOSTING.md) for Docker Compose and the provider settings in one place.

To generate a `SECRET`:

```sh
openssl rand -base64 48
```

### 4. Run the application

```sh
dotnet dev-certs https --trust
dotnet run --project src/FacilityHub
```

The first run also installs the web client's packages, so it takes longer. The API applies any outstanding database migrations when it starts.

| Address | What it serves |
| --- | --- |
| `https://localhost:44485` | Web client |
| `http://localhost:5276/swagger` | API documentation |

If the web client does not start by itself, run `npm start` in `src/FacilityHub/ClientApp`.

## Run with Docker

The supported way to run your own instance is Docker Compose. It starts the application and PostGIS together, keeps data in a named volume, and publishes only the application port. Follow [SELF_HOSTING.md](SELF_HOSTING.md) for installation, settings, upgrades, backups and HTTPS.

The image contains both the API and the web client. You can still build and run it by hand if you already have a database:

```sh
docker build -t facility-hub .
docker run --env-file src/FacilityHub/.env -p 8080:80 facility-hub
```

Then open `http://localhost:8080`. Inside a container, `localhost` means the container itself. If the database runs on your computer, use `host.docker.internal` as the host name in `DATABASE_URL` with Docker Desktop.

Use HTTPS in front of the container for any public deployment.

## Heroku buildpacks

Run the Node.js buildpack before the .NET buildpack. The root `package.json` selects Node.js 24 for the build. Keep Angular dependencies in `src/FacilityHub/ClientApp`. Publishing `src/FacilityHub/facilityhub.csproj` installs the client build tools and builds the production client.

## Project structure

```text
src/FacilityHub/
  ClientApp/      Angular web client
  Controllers/    API endpoints
  DataContext/    Entity Framework Core context and configuration
  Migrations/     Database migrations
  Models/         Domain models, requests, responses and validators
  Services/       Business logic and external services
  Templates/      Email templates
```

## Contributing

Contributions are welcome. Read the [contributing guide](CONTRIBUTING.md) before you start, and follow the [code of conduct](CODE_OF_CONDUCT.md). Coding agents should also read [AGENTS.md](AGENTS.md).

Please report security problems privately, as described in the [security policy](SECURITY.md).

## Licence

Facility Hub is available under the [GNU Affero General Public License v3.0](LICENSE). If you run a modified version for other people over a network, you must offer them its source code.
