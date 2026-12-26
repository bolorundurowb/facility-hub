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

- **Facilities:** record the name, address and map location of each facility, correct those details later, and archive a facility that is no longer in use. Archived facilities keep their issues and documents, but they no longer appear in the default lists.
- **People:** invite owners, managers and tenants by email address. Owners can remove an owner or demote an owner to manager, and owners and managers can remove managers. A facility cannot be left without an owner.
- **Tenancies:** keep tenant contact details, tenancy periods and payment dates.
- **Issues:** let tenants report problems, then follow each one through validation, repair and closure, with a log of every change.
- **Documents:** attach files such as tenancy agreements and evidence of an issue.
- **Dashboard:** see totals for the facilities and issues linked to your account.

## Technology

| Part | Built with |
| --- | --- |
| API | ASP.NET Core and Entity Framework Core |
| Web client | Angular and CoreUI |
| Database | PostgreSQL with the PostGIS extension |
| File storage | Cloudinary |
| Email | Mailgun |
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
| `CLOUDINARY_URL` | Cloudinary account URL, used for document uploads | `cloudinary://<key>:<secret>@<cloud-name>` |
| `MAILGUN_DOMAIN` | Mailgun sending domain | `mg.example.com` |
| `MAILGUN_API_KEY` | Mailgun API key | |
| `SENTRY_DSN` | Sentry project address. Leave it empty to turn Sentry off. | |

You need real Cloudinary and Mailgun accounts only to upload documents and send emails. For other local work, use placeholder values in the same format.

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

The image contains both the API and the web client. You need to provide a database.

```sh
docker build -t facility-hub .
docker run --env-file src/FacilityHub/.env -p 8080:80 facility-hub
```

Then open `http://localhost:8080`. Inside a container, `localhost` means the container itself. If the database runs on your computer, use `host.docker.internal` as the host name in `DATABASE_URL` with Docker Desktop.

Use HTTPS in front of the container for any public deployment.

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
