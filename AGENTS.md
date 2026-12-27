# AGENTS.md

Instructions for coding agents working on Facility Hub, a web application for managing facilities, tenancies and maintenance issues. People should start with [README.md](README.md) and [CONTRIBUTING.md](CONTRIBUTING.md).

## Commands

Run these from the repository root unless stated otherwise.

| Task | Command |
| --- | --- |
| Build the API | `dotnet build` |
| Run the API and web client | `dotnet run --project src/FacilityHub` |
| Run one test project | `dotnet test <path-to-project>` |
| Add a migration | `dotnet ef migrations add <Name> --project src/FacilityHub` |
| Install web client packages | `npm ci` in `src/FacilityHub/ClientApp` |
| Build the web client | `npm run build` in `src/FacilityHub/ClientApp` |
| Run the web client tests | `npm test` in `src/FacilityHub/ClientApp` |

- A Debug build runs `npm install` when `ClientApp/node_modules` is missing. Use `-c Release` to build only the API.
- `dotnet publish` always builds the web client as well.
- Take framework and package versions from `facilityhub.csproj` and `ClientApp/package.json`, not from memory.

## Where things belong

| Path under `src/FacilityHub/` | Responsibility |
| --- | --- |
| `Controllers/` | HTTP concerns only: find the caller, call services, return a response |
| `Services/Interfaces`, `Services/Implementations` | Business operations, database queries and external services |
| `Models/Data/` | Domain entities and the rules for changing them |
| `Models/Request/`, `Models/Response/`, `Models/DTOs/` | API contracts |
| `Models/Validators/` | FluentValidation rules for requests |
| `DataContext/` | Entity Framework Core context, entity configuration and converters |
| `Mappings.cs` | Mapster mappings that need custom rules |
| `Templates/` | Handlebars email templates |
| `ClientApp/src/app/` | Angular client, with API calls in `services/` |

## API conventions

- Controllers inherit from `ApiController`, which requires a signed-in user and sets the `api/[controller]` route. Mark public endpoints with `[AllowAnonymous]`.
- Get the caller with `User.GetCallerId()`. Never accept the caller's ID from the request.
- Access rules live in the service queries. Filter by the caller's ID, so that a record the caller cannot see is treated as not found.
- `IFacilityService.FindById` also returns facilities to their tenant. Finding a facility does not prove that the caller owns or manages it, so check the role separately when an action is not meant for tenants.
- Return response models, not entities. Use the `ApiController` helpers for messages.
- Validation failures return status 412, not 400.
- Register new services in `Startup.ConfigureServices`. Validators and Mapster registrations are found automatically.

## Domain and database conventions

- Entities have private setters. Change them through methods on the entity.
- Issues follow this path: `Filed`, `Validated`, `RepairScheduled`, `Repaired`, `Closed`. A filed issue can instead become `Duplicate`. Status changes go through `Issue` so that each one is logged.
- Email addresses are stored trimmed and in lower case. Normalise input in the same way before comparing.
- The database is PostgreSQL with PostGIS and `uuid-ossp`. Test queries against PostgreSQL, not an in-memory provider.
- Location points store longitude as X and latitude as Y.
- Generate migrations with the command above. Do not write them by hand or edit merged ones.
- Migrations run when the application starts. `DatabaseMigrationService` logs a failure but lets the application continue, so check the log after changing the model.

## Configuration

Settings come from environment variables or `src/FacilityHub/.env`. When you add one, update `.env.example` and the table in the README. Never commit or print real credentials, and never call the live Mailgun, Cloudinary or Sentry services from a test.

## Style

- Match nearby code. The API uses file-scoped namespaces, primary constructors and nullable reference types.
- The web client uses two-space indentation, single quotes and the `fh` component prefix.
- Write prose and comments in UK English. Comments should explain why, not repeat the code.
- Keep changes focused. Avoid unrelated refactoring and new dependencies that existing code can replace.
- New dependencies must have a licence compatible with AGPL-3.0.

## Git

- Branch from `dev` and open pull requests into `dev`.
- Use the names and prefixes in [CONTRIBUTING.md](CONTRIBUTING.md#branches-commits-and-pull-request-titles).
- Do not add AI tool attribution to commits or pull requests.
- Commit, push or open a pull request only when asked.

## Before you finish

1. Build each part you changed, and run the affected tests.
2. Check the full diff for unrelated edits, build output and secrets.
3. Update the documentation when setup, settings or behaviour changes.
4. Report exactly which checks you ran and any that failed or were skipped.
