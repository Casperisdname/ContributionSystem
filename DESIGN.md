# Contribution & Benefits System: System Design

## 1. Technology

| Concern | Choice |
|---|---|
| Framework | ASP.NET Core Web API (C#, built with the .NET 11 SDK; no version-specific features used) |
| Data access | Entity Framework Core. `AppDbContext` acts as the repository and unit of work |
| Database | SQLite (zero setup, reviewer can clone and run) |
| Validation | FluentValidation (request validation) plus business-rule checks in services |
| Background processing | .NET `BackgroundService` (hosted service) with a manual trigger endpoint |
| Error handling | Global exception middleware mapping domain exceptions to HTTP status codes |
| Configuration | `appsettings.json` and the Options pattern (business rules are changeable without code changes) |
| Testing | xUnit, written test-first (TDD), using in-memory SQLite for service tests |

## 2. Business Rules and Assumptions

| # | Rule |
|---|---|
| R1 | **Registration:** a member must be **older than 18** (age greater than 18). Full name, email, date of birth, salary and employment start date are required. Email must be unique (case-insensitive). |
| R2 | **Monthly contribution:** applies to **Active** members only. Amount = `MonthlySalary x 5%` (configurable). Only **one monthly contribution per member per month** (enforced by a unique index and by a check in the service). |
| R3 | **Voluntary contribution:** member must exist and be Active. Amount must be greater than zero and at least the configured minimum (default 1,000). Recorded against the current month. |
| R4 | **Benefit eligibility:** the member is registered, **and** (has at least **5 years** of service **OR** has exited the company), **and** the required documents (ID and Employment Record) are present and verified. |
| R5 | **Basic benefit:** `TotalContributions + (TotalContributions x 2% x YearsOfService)`. Years of service are completed years from the employment start date to the end date (or today if still employed). Rate and years threshold are configurable. |
| R6 | **One benefit per member:** once a claim is approved, further claims are rejected. |
| R7 | **Background job:** runs monthly, processes all Active members, skips members already processed for that month, logs per-member failures without stopping the run, and records every run in `JobRun`. |

Other assumptions:
- Documents are uploaded as records (type only, no file storage) and verified in a separate step (an HR or admin action). Authentication and authorization are out of scope to keep the system minimal.
- A member becomes "Exited" through an explicit exit action with an end date that cannot be before the start date.
- Rejected benefit requests return an error (422) and are not stored.
- All dates are handled in UTC. "Now" comes from `TimeProvider`, so time-based rules are testable.

## 3. API Endpoints

| Method | Route | Purpose | Success | Errors |
|---|---|---|---|---|
| POST | `/api/members` | Register member | 201 | 400 validation, 409 duplicate email |
| GET | `/api/members/{id}` | Get member | 200 | 404 |
| PATCH | `/api/members/{id}/exit` | Mark member as exited | 200 | 404, 422 |
| POST | `/api/members/{id}/documents` | Add document record | 201 | 404 |
| PATCH | `/api/documents/{id}/verify` | Verify document | 200 | 404 |
| POST | `/api/members/{id}/contributions/voluntary` | Voluntary contribution | 201 | 400, 404, 422 |
| POST | `/api/members/{id}/benefit-claims` | Claim benefit | 201 | 404, 422 |
| POST | `/api/jobs/monthly-contributions` | Manually trigger the monthly job | 200 | 500 |

## 4. Solution Architecture

```mermaid
flowchart TB
  Client["Client / Swagger / PowerShell"]

  subgraph API["API Layer (ASP.NET Core Controllers)"]
    MC["MembersController"]
    DC["DocumentsController"]
    CC["ContributionsController"]
    BC["BenefitsController"]
    JC["JobsController (manual trigger)"]
    EH["Global Error Handling Middleware"]
  end

  subgraph VAL["Validation Components"]
    V1["RegisterMemberValidator (age greater than 18, required fields)"]
    V2["VoluntaryContributionValidator (amount greater than 0, minimum amount)"]
  end

  subgraph BLL["Business Logic Layer (Services)"]
    MS["MemberService"]
    DS["DocumentService"]
    CS["ContributionService"]
    ES["EligibilityService"]
    BCALC["BenefitCalculator"]
  end

  subgraph CFG["Configuration (appsettings.json)"]
    OPT["BenefitOptions and ContributionOptions"]
  end

  subgraph DAL["Data Access Layer (EF Core)"]
    CTX["AppDbContext"]
    DB[("SQLite Database")]
  end

  subgraph BG["Background Job Processor (async)"]
    JOB["MonthlyContributionJob (BackgroundService, hourly check)"]
    RUNNER["MonthlyJobRunner (logs JobRun)"]
  end

  Client --> MC & DC & CC & BC & JC
  MC --> V1
  CC --> V2
  MC --> MS
  DC --> DS
  CC --> CS
  BC --> ES
  ES --> BCALC
  JC -.->|triggers| RUNNER
  JOB -.->|async, hourly check| RUNNER
  RUNNER -.->|monthly run| CS
  RUNNER --> CTX
  OPT -.-> CS
  OPT -.-> ES
  OPT -.-> BCALC
  MS --> CTX
  DS --> CTX
  CS --> CTX
  ES --> CTX
  CTX --> DB
  API --> EH
```

## 5. Entity Relationship Diagram

```mermaid
erDiagram
  MEMBER ||--o{ CONTRIBUTION : makes
  MEMBER ||--o{ DOCUMENT : submits
  MEMBER ||--o{ BENEFIT_CLAIM : requests

  MEMBER {
    guid Id PK "required"
    string FullName "required, max 150"
    date DateOfBirth "required, age greater than 18"
    string Email UK "required, unique, max 254"
    decimal MonthlySalary "required, greater than 0"
    string EmploymentStatus "required: Active or Exited"
    date EmploymentStartDate "required"
    date EmploymentEndDate "optional, set on exit"
    datetime CreatedAt "required"
  }

  CONTRIBUTION {
    guid Id PK "required"
    guid MemberId FK "required, indexed"
    string Type "required: Monthly or Voluntary"
    decimal Amount "required, greater than 0"
    string ContributionMonth "required, format yyyy-MM"
    string Status "required: Processed or Failed"
    datetime CreatedAt "required"
  }

  DOCUMENT {
    guid Id PK "required"
    guid MemberId FK "required, indexed"
    string DocType "required: Id or EmploymentRecord"
    bool IsVerified "required, default false"
    datetime UploadedAt "required"
  }

  BENEFIT_CLAIM {
    guid Id PK "required"
    guid MemberId FK "required, indexed"
    decimal Amount "required"
    string Status "required: Approved or Rejected"
    string RejectionReason "optional"
    datetime CalculatedAt "required"
  }

  JOB_RUN {
    guid Id PK "required"
    string JobName "required"
    datetime StartedAt "required"
    datetime FinishedAt "optional"
    string Status "required: Running, Success, PartialFailure, Failed"
    string ErrorMessage "optional"
  }
```

**Cardinality:** one Member has zero or many Contributions, Documents and Benefit Claims. Each of those belongs to exactly one Member. `JOB_RUN` is a standalone audit log.

**Constraints and indexes:**
- Unique index on `Member.Email`.
- Unique composite index on `(MemberId, ContributionMonth)` filtered to `Type = Monthly`, so a member can never be charged twice for the same month (voluntary contributions are unrestricted).
- Index on every `MemberId` foreign key.
- Foreign keys use `ON DELETE RESTRICT` (financial records are never silently deleted).
- Money columns use fixed precision (18,2).

## 6. Business Process Flows (Swimlanes)

### 6.1 Member Registration

```mermaid
flowchart LR
  subgraph Member
    A["Submit registration"]
    Z["Receive confirmation or error"]
  end
  subgraph API["API Layer"]
    B["Receive request"]
  end
  subgraph VAL["Validation"]
    C{"Required fields valid?"}
    D{"Age greater than 18?"}
  end
  subgraph BLL["Business Logic"]
    E{"Email already registered?"}
    F["Create member with status Active"]
  end
  subgraph DAL["Data Access"]
    G[("Save member")]
  end
  A --> B --> C
  C -- No --> X1["400 Validation error"] --> Z
  C -- Yes --> D
  D -- No --> X2["400 Must be older than 18"] --> Z
  D -- Yes --> E
  E -- Yes --> X3["409 Already registered"] --> Z
  E -- No --> F --> G --> H["201 Created"] --> Z
```

### 6.2 Monthly Contribution Processing

```mermaid
flowchart LR
  subgraph Scheduler["Background Job"]
    A["Monthly trigger or manual trigger"]
    B["Log JobRun: Running"]
    L["Log JobRun: Success or PartialFailure"]
  end
  subgraph BLL["Business Logic"]
    C["Load Active members"]
    D{"Monthly contribution already exists for this month?"}
    E["Amount = salary x 5 percent"]
    K["Skip member"]
    N{"More members?"}
  end
  subgraph DAL["Data Access"]
    F[("Save contribution")]
  end
  subgraph ERR["Error Handling"]
    G["Log failure and continue"]
  end
  A --> B --> C --> N
  N -- Yes --> D
  D -- Yes --> K --> N
  D -- No --> E --> F
  F -- Saved --> N
  F -- Error --> G --> N
  N -- No --> L
```

### 6.3 Voluntary Contribution

```mermaid
flowchart LR
  subgraph Member
    A["Submit voluntary contribution"]
    Z["Receive result"]
  end
  subgraph API["API Layer"]
    B["Receive request"]
  end
  subgraph VAL["Validation"]
    C{"Amount valid and at least the minimum?"}
  end
  subgraph BLL["Business Logic"]
    D{"Member exists?"}
    E{"Member is Active?"}
    F["Create Voluntary contribution for current month"]
  end
  subgraph DAL["Data Access"]
    G[("Save contribution")]
  end
  A --> B --> C
  C -- No --> X1["400 Validation error"] --> Z
  C -- Yes --> D
  D -- No --> X2["404 Not found"] --> Z
  D -- Yes --> E
  E -- No --> X3["422 Member not active"] --> Z
  E -- Yes --> F --> G --> H["201 Created"] --> Z
```

### 6.4 Benefit Eligibility and Calculation

```mermaid
flowchart LR
  subgraph Member
    A["Request benefit"]
    Z["Receive result"]
  end
  subgraph API["API Layer"]
    B["Receive request"]
  end
  subgraph BLL["Business Logic"]
    C{"Member registered?"}
    C2{"Benefit already approved?"}
    D{"Years of service at least 5 OR member exited?"}
    E{"ID and Employment Record verified?"}
    F["Sum contributions and calculate basic benefit"]
  end
  subgraph DAL["Data Access"]
    G[("Save BenefitClaim as Approved")]
  end
  A --> B --> C
  C -- No --> X1["404 Not registered"] --> Z
  C -- Yes --> C2
  C2 -- Yes --> X4["422 Already claimed"] --> Z
  C2 -- No --> D
  D -- No --> X2["422 Service period not met"] --> Z
  D -- Yes --> E
  E -- No --> X3["422 Documents missing"] --> Z
  E -- Yes --> F --> G --> H["201 Return benefit amount"] --> Z
```

## 7. Sequence Diagrams

### 7.1 Member Registration

```mermaid
sequenceDiagram
  actor Client
  participant API as MembersController
  participant Val as RegisterMemberValidator
  participant Svc as MemberService
  participant Db as AppDbContext and SQLite

  Client->>API: POST /api/members
  API->>Val: Validate(request)
  alt invalid fields or age not greater than 18
    Val-->>API: Validation errors
    API-->>Client: 400 Bad Request
  else valid
    Val-->>API: OK
    API->>Svc: RegisterAsync(request)
    Svc->>Db: Any member with this email?
    Db-->>Svc: result
    alt email exists
      Svc-->>API: DuplicateMemberException
      API-->>Client: 409 Conflict (via error middleware)
    else new email
      Svc->>Db: Add member and SaveChanges
      Db-->>Svc: saved
      Svc-->>API: Member
      API-->>Client: 201 Created
    end
  end
```

### 7.2 Monthly Contribution Processing

```mermaid
sequenceDiagram
  participant Job as MonthlyContributionJob
  participant Svc as ContributionService
  participant Db as AppDbContext and SQLite

  Job->>Db: Insert JobRun (Running)
  Job->>Svc: ProcessMonthlyAsync(month)
  Svc->>Db: Load Active members
  Db-->>Svc: members
  Svc->>Db: Load members already charged for this month
  Db-->>Svc: member ids
  loop each active member
    alt already charged this month
      Svc->>Svc: Skipped plus 1
    else not yet charged
      Svc->>Svc: amount = salary x 5 percent
      Svc->>Db: Add contribution and SaveChanges
      alt save fails
        Svc->>Svc: Log error, Failed plus 1, continue
      else saved
        Svc->>Svc: Processed plus 1
      end
    end
  end
  Svc-->>Job: summary (processed, skipped, failed)
  Job->>Db: Update JobRun (Success or PartialFailure)
```

### 7.3 Voluntary Contribution Processing

```mermaid
sequenceDiagram
  actor Client
  participant API as ContributionsController
  participant Val as VoluntaryContributionValidator
  participant Svc as ContributionService
  participant Db as AppDbContext and SQLite

  Client->>API: POST /api/members/{id}/contributions/voluntary
  API->>Val: Validate(amount)
  alt amount not greater than 0 or below minimum
    Val-->>API: errors
    API-->>Client: 400 Bad Request
  else valid
    API->>Svc: AddVoluntaryAsync(memberId, amount)
    Svc->>Db: Find member
    Db-->>Svc: member or none
    alt member not found
      Svc-->>API: NotFoundException
      API-->>Client: 404 Not Found
    else member not Active
      Svc-->>API: BusinessRuleException
      API-->>Client: 422 Unprocessable
    else active member
      Svc->>Db: Add Voluntary contribution (current month) and SaveChanges
      Svc-->>API: Contribution
      API-->>Client: 201 Created
    end
  end
```

### 7.4 Basic Benefit Calculation

```mermaid
sequenceDiagram
  actor Client
  participant API as BenefitsController
  participant Elig as EligibilityService
  participant Calc as BenefitCalculator
  participant Db as AppDbContext and SQLite

  Client->>API: POST /api/members/{id}/benefit-claims
  API->>Elig: ClaimBenefitAsync(memberId)
  Elig->>Db: Load member with documents
  Db-->>Elig: member or none
  alt member not found
    Elig-->>API: NotFoundException
    API-->>Client: 404 Not Found
  else
    Elig->>Db: Any approved claim for member?
    alt already claimed
      Elig-->>API: BusinessRuleException
      API-->>Client: 422 Already claimed
    else not claimed
      Elig->>Elig: years of service, exited status
      alt service under 5 years and not exited
        Elig-->>API: BusinessRuleException
        API-->>Client: 422 Service period not met
      else service rule satisfied
        alt required documents not verified
          Elig-->>API: BusinessRuleException
          API-->>Client: 422 Documents missing
        else documents verified
          Elig->>Db: Load processed contribution amounts
          Db-->>Elig: amounts
          Elig->>Calc: Calculate(total, years)
          Calc-->>Elig: benefit amount
          Elig->>Db: Add claim (Approved) and SaveChanges
          Elig-->>API: BenefitClaim
          API-->>Client: 201 Created (amount)
        end
      end
    end
  end
```

### 7.5 Background Job Execution

```mermaid
sequenceDiagram
  participant Host as ASP.NET Host
  participant Job as MonthlyContributionJob
  participant Runner as MonthlyJobRunner
  participant Svc as ContributionService
  participant Db as AppDbContext and SQLite
  actor Admin
  participant JC as JobsController

  Host->>Job: StartAsync (application startup)
  loop every hour until application stops
    Job->>Runner: RunScheduledAsync()
    alt not the 1st of the month, or already ran this month
      Runner-->>Job: nothing to do
    else run is due
      Runner->>Db: Insert JobRun (Running)
      Runner->>Svc: ProcessMonthlyAsync(current month)
      alt unexpected error
        Runner->>Db: Update JobRun (Failed, ErrorMessage)
        Runner-->>Job: error
        Job->>Job: Log error, retry on next tick
      else completes
        Svc-->>Runner: summary
        Runner->>Db: Update JobRun (Success or PartialFailure)
        Runner-->>Job: summary
      end
    end
  end
  Admin->>JC: POST /api/jobs/monthly-contributions
  JC->>Runner: RunNowAsync()
  Runner->>Db: Insert JobRun (Running)
  Runner->>Svc: ProcessMonthlyAsync(current month)
  Svc-->>Runner: summary
  Runner->>Db: Update JobRun (Success or PartialFailure)
  Runner-->>JC: summary
  JC-->>Admin: 200 OK
  Host->>Job: StopAsync (application shutdown)
```
