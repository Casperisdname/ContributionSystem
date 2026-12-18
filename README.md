# Contribution & Benefits System

A backend API for managing pension-style member contributions and benefit eligibility, built with **ASP.NET Core**, **EF Core (SQLite)** and **xUnit**. Developed test-first (TDD).

> Design documentation (architecture, ERD, swimlanes, sequence diagrams): see [DESIGN.md](DESIGN.md).

## What it does

- **Registers members** (must be older than 18, unique email).
- **Processes monthly contributions** automatically through a background job (5% of salary by default, one per member per month).
- **Accepts voluntary contributions** from active members.
- **Tracks documents** (ID, Employment Record) and their verification.
- **Calculates and approves benefits** when a member is eligible: registered, **and** (5+ years of service **or** has exited), **and** all required documents are verified.

## Tech stack

| Concern | Choice |
|---|---|
| Framework | ASP.NET Core Web API (C#) |
| Data access | Entity Framework Core (`AppDbContext` as repository and unit of work) |
| Database | SQLite (no setup, created automatically on first run) |
| Validation | FluentValidation plus business-rule checks in services |
| Background job | `BackgroundService` with a manual trigger endpoint |
| Error handling | Global exception middleware (domain exceptions mapped to HTTP codes) |
| Configuration | `appsettings.json` and the Options pattern |
| Tests | xUnit, in-memory SQLite, frozen clock (`TimeProvider`) |

## Getting started

Requirements: [.NET SDK](https://dotnet.microsoft.com/download) (developed on .NET 11; no version-specific features are used).

```bash
git clone https://github.com/Casperisdname/ContributionSystem.git
cd ContributionSystem

# run the tests
dotnet test

# run the API (creates contributions.db automatically)
cd ContributionSystem.Api
dotnet run
```

The API listens on the URL printed at startup (by default `http://localhost:5238`).

> Stop the API before running `dotnet test`, otherwise Windows keeps the executable locked.

## Configuration

Business rules live in `ContributionSystem.Api/appsettings.json`, so they can change without touching code:

```json
"Benefit": {
  "MinimumYearsOfService": 5,
  "BonusRatePerYear": 0.02
},
"Contribution": {
  "MonthlySalaryRate": 0.05,
  "MinimumVoluntaryAmount": 1000
}
```

## Business rules

| # | Rule |
|---|---|
| R1 | Registration: member must be **older than 18**; name, email, date of birth, salary and start date required; email unique (case-insensitive). |
| R2 | Monthly contribution: Active members only, `salary x 5%`, **one per member per month** (unique index plus service check). |
| R3 | Voluntary contribution: member must exist and be Active; amount greater than 0 and at least the configured minimum. |
| R4 | Benefit eligibility: registered, **and** (service of at least 5 years **or** exited), **and** ID and Employment Record documents verified. |
| R5 | Basic benefit: `TotalContributions + (TotalContributions x 2% x YearsOfService)`. |
| R6 | One approved benefit per member. |
| R7 | Monthly job: processes Active members, skips those already charged, continues past individual failures, records every run in `JobRun`. |

## API endpoints

| Method | Route | Purpose | Success | Errors |
|---|---|---|---|---|
| POST | `/api/members` | Register member | 201 | 400, 409 |
| GET | `/api/members/{id}` | Get member | 200 | 404 |
| PATCH | `/api/members/{id}/exit` | Mark member as exited | 200 | 404, 422 |
| POST | `/api/members/{id}/documents` | Add document record | 201 | 404 |
| PATCH | `/api/documents/{id}/verify` | Verify document | 200 | 404 |
| POST | `/api/members/{id}/contributions/voluntary` | Voluntary contribution | 201 | 400, 404, 422 |
| POST | `/api/members/{id}/benefit-claims` | Claim benefit | 201 | 404, 422 |
| POST | `/api/jobs/monthly-contributions` | Run the monthly job now | 200 | 500 |

Errors are returned as JSON: `{ "status": 422, "error": "message" }`, or a list of field errors for validation failures.

## Try it (PowerShell)

With the API running:

```powershell
$base = "http://localhost:5238"
$json = "application/json"

# 1. Register a member
$body = @{
  fullName = "Demo Member"
  email = "demo$(Get-Random)@example.com"
  dateOfBirth = "1995-05-20"
  monthlySalary = 250000
  employmentStartDate = "2020-01-06"
} | ConvertTo-Json
$m = Invoke-RestMethod -Method Post -Uri "$base/api/members" -ContentType $json -Body $body
$id = $m.id

# 2. Voluntary contribution
Invoke-RestMethod -Method Post -Uri "$base/api/members/$id/contributions/voluntary" -ContentType $json -Body '{"amount": 50000}'

# 3. Add and verify both required documents
$d1 = Invoke-RestMethod -Method Post -Uri "$base/api/members/$id/documents" -ContentType $json -Body '{"docType":"Id"}'
$d2 = Invoke-RestMethod -Method Post -Uri "$base/api/members/$id/documents" -ContentType $json -Body '{"docType":"EmploymentRecord"}'
Invoke-RestMethod -Method Patch -Uri "$base/api/documents/$($d1.id)/verify"
Invoke-RestMethod -Method Patch -Uri "$base/api/documents/$($d2.id)/verify"

# 4. Claim the benefit (6 years of service: 50,000 + 2% x 6 x 50,000 = 56,000)
Invoke-RestMethod -Method Post -Uri "$base/api/members/$id/benefit-claims"

# 5. Run the monthly job manually (run twice: the second run skips everyone)
Invoke-RestMethod -Method Post -Uri "$base/api/jobs/monthly-contributions"
```

## Project structure

```
ContributionSystem/
  ContributionSystem.Api/
    Controllers/    HTTP endpoints (API layer)
    Validators/     FluentValidation rules
    Services/       Business logic (members, documents, contributions, eligibility, benefit calc, job runner)
    Data/           AppDbContext (EF Core data access)
    Domain/         Entities and enums
    Dtos/           Request and response models
    Jobs/           MonthlyContributionJob (BackgroundService)
    Middleware/     Global error handling
    Exceptions/     Domain exceptions
  ContributionSystem.Tests/   xUnit tests
  DESIGN.md                   Architecture, ERD, swimlanes, sequence diagrams
```

## Testing approach (TDD)

Each feature was written test-first: a failing test, then the minimum code to pass. Tests cover:

- Registration validation (age boundary cases: under 18, exactly 18, 19; required fields; email; salary)
- Duplicate emails (including different casing), not-found handling, member exit
- Voluntary and monthly contributions (active-only, no double-charging when the job re-runs)
- Eligibility (service period, exited members, missing or unverified documents, repeat claims)
- Benefit calculation
- Job runner (success, partial failure, crash, first-of-month rule, once-per-month rule)

Service tests run against a real in-memory SQLite database, so constraints and queries are exercised for real. "Now" is injected through `TimeProvider`, so date-based rules are deterministic.

## Assumptions and design decisions

- "Greater than 18" is implemented literally: a member must be **older than 18** (exactly 18 is rejected). It is one constant to change (`RegisterMemberValidator.MinimumAge`, and `>` to `>=`).
- Documents are stored as records (type and verified flag only, no file storage); verification is a separate step, as an HR/admin action.
- Authentication and authorization are out of scope to keep the system minimal.
- Rejected benefit requests return an error (422) and are not stored.
- Dates are UTC.

## Known limitations and future improvements

- **Scheduler:** the monthly job runs in-process, hourly checking for the 1st of the month. If the app is down that day, the run is missed until the manual endpoint is called. In production, use a durable scheduler (Hangfire, Quartz, or a platform cron job).
- **Database:** `EnsureCreated()` keeps setup simple; a real deployment would use EF Core migrations and a server database (PostgreSQL or SQL Server).
- **Multiple instances:** the job is not distributed-lock protected; running several instances could attempt the same month twice (the unique index still prevents duplicate charges).
- **Money sums** are calculated in memory because SQLite cannot aggregate decimals; on SQL Server or PostgreSQL this moves to the database.
- No authentication, file uploads for documents, pagination or audit trail beyond `JobRun`.
