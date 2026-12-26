# Banking System

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2022-CC2927?logo=microsoftsqlserver)
![xUnit](https://img.shields.io/badge/tests-xUnit-5E2750)
![Status](https://img.shields.io/badge/status-in%20development-orange)

A digital banking REST API built with **ASP.NET Core Web API (.NET 10)** and **SQL Server 2022**, using a **stored-procedure-first architecture**: every business rule and every write transaction lives in T-SQL stored procedures, and the API is a thin, validated, authenticated layer on top. Authentication uses **JWT Bearer tokens**, and account onboarding uses **OTP** verification.

The system is designed for three roles:

- **Customer**: onboarding, bank accounts, transfers and payments, cards, loans, savings
- **Employee**: counter transactions, loan approval, customer lookup
- **Admin**: staff and branch management, account locking, statistics

> **Project scope:** this is a portfolio and learning project. It is not a production banking system. The database layer is complete, and the API is being built feature by feature (see [Project status](#project-status)).

---

## Table of contents

- [Project status](#project-status)
- [Tech stack](#tech-stack)
- [Architecture](#architecture)
- [Security](#security)
- [API overview](#api-overview)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [Testing](#testing)
- [Documentation](#documentation)
- [Contributing workflow](#contributing-workflow)
- [Author](#author)

## Project status

| Milestone | Scope | Status |
|---|---|---|
| Database | Schema, views, triggers, 66 stored procedures, seed data | Done |
| M0: Foundation | Solution scaffold, platform core (envelope, error handling, JSON converters), public branch list | Done |
| M1: Onboarding | Registration, OTP, activation, login, `GET /api/auth/me` | In progress. Done: Tasks 3–4. Next: password management, profiles, staff and branch administration |
| M2: Core banking | Bank accounts, deposit/withdraw, transfers, payments, beneficiaries | Not started |
| M3: Products | Cards, loans, amortization schedule, savings, maturity job | Not started |
| M4: Operations | Notifications, account locking, login history, statistics | Not started |
| M5: Release readiness | Security hardening | Not started |

Task-level details and acceptance criteria: [`PLAN.md`](PLAN.md).

## Tech stack

| Concern | Technology |
|---|---|
| API | ASP.NET Core Web API, C#, .NET 10 |
| Data access | ADO.NET (`Microsoft.Data.SqlClient`) calling stored procedures. No ORM |
| Database | SQL Server 2022 / SQL Server Express |
| Authentication | JWT Bearer, OTP |
| API docs | OpenAPI + Swagger UI |
| Testing | xUnit, `WebApplicationFactory`, integration tests against a real database |
| Infrastructure | Docker Compose (SQL Server only) |

## Architecture

The code is organized as **vertical slices**: each business feature owns its own folder under `Features/`.

```mermaid
flowchart LR
    Client[HTTP client] --> MW[Middleware<br/>correlation id, exception handler,<br/>authentication, authorization]
    MW --> C[Controller]
    C --> S[Service]
    S --> R[Repository]
    R --> D[Data layer<br/>SqlClient]
    D --> SP[(SQL Server<br/>dbo.sp_* / vw_*)]
    S -. other features .-> I[I&lt;Other&gt;Service]
```

| Layer | Responsibility |
|---|---|
| **Controller** | Maps the route, binds and validates the request DTO, wraps the result in the standard response envelope |
| **Service** | Application logic that belongs in C#: password hashing, token issuing, OTP handling, orchestration |
| **Repository** | One method per stored procedure: passes parameters and maps result rows to records |
| **Data** (`Data/`) | The only place that opens SQL Server connections and executes stored procedures |
| **Common** (`Common/`) | Response envelope, global exception handler, error-code catalog, JSON converters, `ICurrentUser` |

### Why stored procedures

- **Single source of truth.** Business rules, validation and concurrency handling were already written and tested in T-SQL. Re-implementing them in C# would mean two copies of every rule to keep in sync.
- **Transactions live in the database.** Each write procedure runs its own `BEGIN TRAN / COMMIT / ROLLBACK`. The API never opens a transaction.
- **One write request, one write procedure.** A request that changes data calls exactly one write procedure, so a request either fully succeeds or fully rolls back.
- **Trade-off:** there are no automatic migrations. Schema changes are made in `.sql` files and applied with `database/deploy.ps1`.

Features depend on each other **through service interfaces only** (feature A calls `IBService`, never `BRepository`).

Full design and decision records: [`docs/architecture/system_design.md`](docs/architecture/system_design.md).

## Security

| Mechanism | Status | Details |
|---|---|---|
| JWT Bearer authentication | Implemented | HMAC-signed tokens with `sub`, `username` and `role` claims, 60-minute lifetime, no clock skew. No refresh tokens |
| Password hashing | Implemented | PBKDF2 via ASP.NET Core `PasswordHasher`. The database stores only the hash |
| OTP verification | Implemented | Required to activate a new account. The code is never returned in API responses. In Development it is written to the log |
| Sensitive data protection | Implemented | `password_hash`, `cvv_hash` and `otp_code` never leave the API. Request DTOs override `ToString()` so passwords and OTP codes are never logged |
| Secret management | Implemented | `Jwt:Secret` comes from user-secrets, never from the repository. The app refuses to start without it |
| Transaction integrity | Implemented | Write procedures own their transactions (see [Architecture](#why-stored-procedures)) |
| Role-based authorization | Planned | Today endpoints only require an authenticated user (`[Authorize]`). Role policies come with the admin and staff tasks |
| Account status check on each request | Planned | Locked or disabled accounts are rejected at login, but tokens that are already issued stay valid until they expire |
| OTP delivery by email | Planned | Not implemented yet |

## API overview

When the API runs in Development, interactive documentation is served by **Swagger UI** at `/swagger`. The full contract (endpoints, JSON formats, error codes) is in [`docs/api/api_contract.md`](docs/api/api_contract.md).

Every endpoint returns the same envelope:

```json
{ "success": true, "message": "...", "data": { }, "error": null }
```

When a stored procedure rejects a request, `error.code` is the exact number the procedure `THROW`s, and the HTTP status is derived from it.

### Example flow: onboarding

```mermaid
sequenceDiagram
    participant C as Client
    participant A as API
    C->>A: POST /api/auth/register
    A-->>C: account (status: Pending)
    C->>A: POST /api/auth/otp (purpose: Register)
    A-->>C: otpId, expiresAt (code delivered out of band)
    C->>A: POST /api/auth/otp/verify
    C->>A: POST /api/auth/activate
    A-->>C: account (status: Active)
    C->>A: POST /api/auth/login
    A-->>C: JWT + account
    C->>A: GET /api/auth/me (Bearer token)
```

Register request:

```http
POST /api/auth/register
Content-Type: application/json

{
  "username": "alice",
  "email": "alice@example.com",
  "phoneNumber": "0901234567",
  "password": "<at least 8 characters>"
}
```

Login response, abbreviated:

```json
{
  "success": true,
  "message": "Login successful",
  "data": {
    "token": "<jwt>",
    "account": { "accountId": 1, "username": "alice", "role": "Customer", "status": "Active", "...": "..." }
  },
  "error": null
}
```

## Getting started

### Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [PowerShell 7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell) (`pwsh`) and `sqlcmd`
- **Either** a local SQL Server Express instance named `SQLEXPRESS01`, **or** Docker

All commands below run from the repository root in PowerShell.

### 1. Create the database

> **Warning:** `deploy.ps1` drops and recreates the `BankingSystem` database. All existing data in it is lost. `-Seed` loads sample data.

**Option A: local SQL Server Express** (Windows Authentication)

```powershell
pwsh -File database/deploy.ps1 -Seed
```

**Option B: Docker**

```powershell
docker compose up -d
pwsh -File database/deploy.ps1 -Docker -Seed
```

### 2. Configure secrets

```powershell
dotnet user-secrets set "Jwt:Secret" "<random string, at least 32 characters>" --project BankingSystem.Api
```

If you use Docker (option B), also point the connection string at the container:

```powershell
dotnet user-secrets set "ConnectionStrings:BankingSystem" "Server=localhost,1433;Database=BankingSystem;User Id=sa;Password=BankSys_2026!;TrustServerCertificate=True" --project BankingSystem.Api
```

### 3. Run the API

```powershell
dotnet run --project BankingSystem.Api
```

Open `/swagger` on the URL printed in the console.

## Configuration

| Key | Source | Notes |
|---|---|---|
| `ConnectionStrings:BankingSystem` | `appsettings.Development.json` | Defaults to `localhost\SQLEXPRESS01` with Windows Authentication. Override with user-secrets for Docker |
| `Jwt:Secret` | user-secrets | **Required.** The app fails at startup if it is missing. Never commit it |
| `Jwt:Issuer`, `Jwt:Audience` | `appsettings.json` | Both default to `BankingSystem` |

## Testing

```powershell
pwsh -File database/deploy.ps1 -Seed   # tests run against the real database: rebuild it first
dotnet test
```

| Type | What it covers | Examples |
|---|---|---|
| **Integration tests** | Full HTTP round trip: routing, validation, authentication, the real stored procedures and the real database | `Features/Auth/*Tests.cs`, `Features/Branches/BranchApiTests.cs` |
| **Unit tests** | Pure logic with no database | `Common/JsonConverterTests.cs` |

Integration tests use **`WebApplicationFactory<Program>`**, which boots the whole API in memory with its real configuration and middleware pipeline, then sends HTTP requests to it through an in-memory client. Nothing is mocked: the requests reach SQL Server, so the stored procedures are tested exactly as they run in production. For the same reason, the database must be deployed before you run the tests.

## Documentation

Start at [`docs/README.md`](docs/README.md).

| Document | Purpose |
|---|---|
| [`docs/requirements/SRS.md`](docs/requirements/SRS.md) | Requirements: use cases and business rules |
| [`docs/architecture/system_design.md`](docs/architecture/system_design.md) | Architecture, folder layout, design decisions (ADR) |
| [`docs/api/api_contract.md`](docs/api/api_contract.md) | Endpoints, JSON formats, error codes |
| [`docs/database/schema.md`](docs/database/schema.md) | Database table design |
| [`docs/architecture/pipeline.md`](docs/architecture/pipeline.md) | Request pipeline, main business flows, Definition of Done |
| [`docs/guides/`](docs/guides/) | Learning notes on the C# / ASP.NET Core concepts used in each task (Vietnamese) |
| [`PLAN.md`](PLAN.md) | Roadmap and acceptance criteria per task |

## Contributing workflow

- One branch per task (`feat/task-<n>-<short-name>`), merged into `master` through a pull request.
- Commit messages follow [Conventional Commits](https://www.conventionalcommits.org/). See [`docs/process/commit_convention.md`](docs/process/commit_convention.md).
- `dotnet test` must pass before you push.
- Rules for AI coding agents: [`AGENTS.md`](AGENTS.md).

## Author

**Huỳnh Bảo Khang**: [GitHub](https://github.com/khanghb2006)
