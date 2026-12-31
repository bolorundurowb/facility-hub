# Architecture

Facility Hub is a single-host web application. An ASP.NET Core (.NET 10) server provides the REST API and serves the Angular web client, backed by PostgreSQL with PostGIS and external services for file storage, email and error monitoring.

## High-level overview

```text
Browser (Angular 17 + CoreUI + Leaflet)
        │
        │  HTTPS / JSON + JWT Bearer
        ▼
ASP.NET Core API (src/FacilityHub/)
  ├── Controllers        HTTP endpoints, auth and request routing
  ├── Validators         FluentValidation request checks
  ├── Services           Business logic and external integrations
  ├── DataContext        EF Core + Npgsql + NetTopologySuite
  └── Templates          Embedded Handlebars email templates
        │
        ├──► PostgreSQL + PostGIS   (facilities, users, tenancies, issues, documents)
        ├──► File storage           (Cloudinary, local disk or S3-compatible storage)
        ├──► Email                  (Mailgun, SMTP or log-only; invitations, password-reset and issue-status emails)
        └──► Sentry                 (optional error monitoring)
```

## Backend (`src/FacilityHub/`)

### Entry point and pipeline

`Startup.cs` wires up the application:

- **Routing and JSON:** lowercase URLs, string-based enum serialisation, and formatted validation error responses via `ActionContextExtensions`.
- **Validation:** FluentValidation validators are registered automatically from the assembly and run before controller actions.
- **Authentication:** stateless JWT bearer tokens (`JwtBearerDefaults`) signed with a symmetric key from `SECRET`. The token issuer and audience default to `facilityhub.africa` and can be changed with `TOKEN_ISSUER` and `TOKEN_AUDIENCE`. Passwords are hashed with BCrypt in `User`.
- **Mapping:** Mapster (`Mappings.cs`) maps between domain entities and response DTOs.
- **API documentation:** Swagger / OpenAPI is generated with Swashbuckle and served at `/swagger` in development only.
- **CORS:** browser requests are accepted from `FRONTEND_URL`. Development also allows the Angular dev server at `https://localhost:44485` and `http://localhost:44485`.
- **Database migrations:** `DatabaseMigrationService` runs as a hosted service on startup to apply pending Entity Framework Core migrations automatically.
- **Health:** `GET /health` reports whether the database is reachable and no migrations are pending.
- **SPA fallback:** unmatched routes fall back to `index.html` so Angular's client-side router can handle them.

### Controllers

All API controllers inherit from `ApiController` and map cleanly to the main domain areas:

| Controller | Responsibility |
| --- | --- |
| `AuthController` | Registration, sign-in, forgot-password and password reset |
| `UsersController` | Current user profile and password updates |
| `FacilitiesController` | Creating, viewing, editing and archiving facilities, managing owners and managers, tenants, documents and facility-scoped issues |
| `InvitationsController` | Sending and responding to owner, manager and tenant invitations |
| `IssuesController` | Viewing issues, transitioning issue status, and listing or adding comments |
| `StatisticsController` | Dashboard summary counts and insights for the signed-in user |

### Services

Business logic lives behind interfaces in `Services/Interfaces/` with implementations in `Services/Implementations/`:

- `UserService`, `FacilityService`, `IssueService`, `DocumentService`, `StatisticService` handle domain operations against `FacilityHubDbContext`.
- `IMediaHandlerService` uploads, reads and deletes files. `STORAGE_PROVIDER` selects Cloudinary (default), local disk or S3-compatible storage. Local and S3 files are downloaded through authenticated document endpoints.
- `IEmailService` sends invitations, password-reset and issue-status emails. `EMAIL_PROVIDER` selects Mailgun (default), SMTP or log-only. Templates live in `Templates/*.hbs`.

### Data model

`FacilityHubDbContext` configures seven main tables (`Users`, `Facilities`, `FacilityInvitations`, `Tenants`, `Issues`, `IssueComments`, `Documents`), using `uuid-ossp` for UUID primary keys and `DateTimeOffsetConverter` to store timestamps consistently.

- **User and Facility:** a user can own many facilities (`Owned`) and manage many facilities (`Managed`) through many-to-many relationships. Facilities store geographic coordinates using PostGIS / NetTopologySuite.
- **Tenant and TenancyHistory:** a facility can have an active `Tenant` (linked to a `User` once an invitation is accepted). Renewals append periods to the tenant's JSON history, including the period's total rent, currency, payment schedule and payment records. Ending or replacing a tenancy moves it into the facility's previous tenancies, preserving its history and the issues it was filed against.
- **Document:** metadata and storage references attached to facilities or issues.
- **Issue:** each issue has a short 8-character `Code`, description, location, optional remedial action, priority, category, attached `Documents`, optional `Repairer` contact details, an optional scheduled repair window (date, and optionally start and end times), an append-only `Log` (`IssueLogEntry`) recording every status change, and `IssueComment` entries for conversation that does not change the status.

### Multi-unit facilities

A facility without a parent retains the existing single-facility behaviour until its first unit is created. Only a vacant, active top-level facility can become a building. Units have a required parent and cannot contain further units. Creation copies the building address and map location when no unit-specific values are supplied. Those values can be edited independently afterwards.

| Role | Building | Unit |
| --- | --- | --- |
| Building owner | Full facility administration and roll-ups | Inherited owner access to every unit |
| Building manager | Building and unit administration, except owner-only actions | Inherited manager access to every unit |
| Direct unit owner or manager | No building administration | Direct role on that unit alone |
| Current unit tenant | Read-only access to building-wide issues, including related activity and evidence | Own tenancy and issues they filed or that were filed against their tenancy |
| Former unit tenant | Shared access ends with the tenancy | Retains access to issues they filed or that were filed against their tenancy |
| Unconnected user | No access | No access |

Membership inheritance is evaluated from the parent relationship. It applies to issue administration, tenancy and invitation management, facility documents and notifications. Facility invitations and documents remain attached to the specific facility, so a unit document is never returned in a building document list. Building-wide issues are issues filed on a building without a reporting tenancy. A unit tenant cannot modify these issues or their evidence and comments.

Building details include unit occupancy and open issue counts. The building issue list includes issues from its units, while portfolio markers roll up active units. Global dashboard statistics count each visible issue once. Archived units remain accessible for history, and a building can only be archived once all its units are archived.
### Issue lifecycle

Status transitions are enforced directly on the `Issue` entity:

```text
Filed ──► Duplicate
  │
  ▼
Validated ──► RepairScheduled ──► Repaired ──► Closed
                                      │
                                      └──► Filed (filing tenant reopens with a reason)
```

- Tenants, owners and managers can report issues on a facility they are connected to, including vacant facilities. The issue records the user who filed it.
- Managers and owners validate a freshly filed issue (or mark it as a duplicate), schedule a repair with repairer contact details and an optional date and time window, and mark it as repaired. They can also change the priority after reviewing the report.
- Once an issue is marked repaired, the tenant it was filed against can close it. If the facility had no tenant when the issue was filed, an owner or manager can close it.
- The tenant who filed the issue can instead reopen a repaired issue. The issue returns to `Filed`, the tenant's reason is recorded in the log, and managers can validate and schedule it again.
- Status-change emails name the facility and issue code, state the new status and link to the issue. Filing notifies managers and owners. Validation, repair scheduling and marking as repaired notify the user who filed the issue and the tenant it was filed against. Closing confirms to those people and notifies managers and owners. The person who made the change is not emailed, except for the close confirmation. A failed email does not undo the status change.
- Managers and owners invite contributors, set, renew, replace and end tenancies, record and read rent terms and payments, manage facility documents, edit facility details and remove managers. Tenants can see the dates of their current period.
- Only an owner can archive a facility, remove an owner or demote an owner to manager. Those actions fail if the facility has no owner, and they cannot leave a facility without an owner.
- Archived facilities keep their issues and documents, but they are omitted from the default facility lists and dashboard counts.
- Dashboard insights are computed by the statistics service for non-archived facilities connected to the signed-in user. Issue details follow the same issue access rules as the issues list. Insights include current tenancies expiring within the next 60 days, open issues grouped by status, and the average time between filing and closure for issues closed within the last 90 days. Filed and validated issues are overdue after seven full days in the current status. Duplicate issues are excluded from resolution-time measurements.
- An invitation can be claimed only by an account whose email address matches the invited address. Ending or replacing a tenancy expires its unclaimed tenant invitations.
- Invitation emails include the invitation ID, claim token, expiry time and instructions for claiming. A tenant without an account is sent that email when they are set on a facility. Re-inviting an address that has already claimed the invitation is rejected.

## Frontend (`src/FacilityHub/ClientApp/`)

The web client is an Angular 17 application styled with CoreUI and Quicksand typography, using Leaflet (`@asymmetrik/ngx-leaflet`) to display facility locations on maps.

It is split into three routed feature modules:

- **`public/`:** landing page and public navigation.
- **`auth/`:** sign-in, registration, forgot-password and password-reset flows.
- **`dashboard/`:** authenticated workspace containing the summary dashboard, facilities list and details (map, tenant info, documents, issue reporting), issues list and details (status transitions, comments and activity log), and user profile.

Cross-cutting behaviour lives in `app/guards/`, `app/interceptors/` and `app/services/`:

- `auth.guard.ts` in `app/guards/` protects dashboard routes.
- `auth.interceptor.ts` attaches the JWT bearer token to outgoing API requests.
- `error.interceptor.ts` handles API errors and signs the user out on authentication failures.

## Development and production builds

- **Development:** `dotnet run --project src/FacilityHub` launches the ASP.NET Core API and uses `Microsoft.AspNetCore.SpaProxy` to start and proxy the Angular dev server (`npm start` on `https://localhost:44485`).
- **Production / Docker:** `facilityhub.csproj` runs `npm install` and `npm run build -- --configuration production` during `dotnet publish`, copying the compiled Angular bundle into `wwwroot/` so the ASP.NET Core server serves both the API and the static client from a single container. Self-hosted installs use Docker Compose; see [SELF_HOSTING.md](SELF_HOSTING.md).
