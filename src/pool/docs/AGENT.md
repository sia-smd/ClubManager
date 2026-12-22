# ClubManager (pool) — Agent Context Doc

> **Read this first** when developing ClubManager in any Cursor/chat session.  
> Human-oriented deep dive: [`DEVELOPER.md`](./DEVELOPER.md)  
> **Keep both docs updated** when architecture, schema, bot contracts, or domain rules change (see `.cursor/rules/docs-maintenance.mdc`).

---

## What this is

Persian RTL **club/pool management** SaaS web app:

- Members, class packages, attendance, income/buffet, debtors
- Club subscription (daily membership burn, SMS, chat, bot flags)
- Bale/Telegram bots via **embedded SocialBots**

| Item | Value |
|------|--------|
| App root | `E:\pool\ClubManager\src\pool` (git often rooted at `E:\pool\ClubManager`) |
| SocialBots | `E:\SocialBots\bots\src\SocialBots.Infrastructure` (project reference) |
| Stack | ASP.NET Core 9, EF Core + SQL Server, MVC Razor, cookie auth |
| Local URL | `http://localhost:5053` |
| Prod | `https://poolmanager.bamdad.co` |

---

## Hard rules for agents

1. **Tenant = `CompanyId`** on cookie/claims. Never leak cross-company data.
2. **Do not invent EF Migrations** as primary path — schema changes go in `DatabaseSchemaInitializer` idempotent SQL steps.
3. **API envelope:** POST body `{ type: "success", data: {...} }`; responses `ApiResult` via `BaseController.TryApiAsync`.
4. **User-facing errors:** Persian business messages; do not leak stack/SQL. Prefer fixing sanitize allowlists over English exception text with words like `SocialBots`.
5. **Bot tokens:** one active SocialBots `Bot` row per token. Polling must be unique-per-token. External keys: `pool:{companyId}`, `pool:system:{settingId}`.
6. **Session packages:** `EndDate` is computed from start + session count + class days (`SessionScheduleHelper`); UI end date stays disabled.
7. **Build:** stop running `pool.exe` before `dotnet build` (file lock).
8. **Docs:** update `docs/DEVELOPER.md` + this file when behavior/schema/API changes meaningfully.
9. **Commits:** only when user asks.
10. Match existing patterns (`PoolApi`, `PoolTable`, Persian RTL, no drive-by refactors).

---

## Layout cheat sheet

```
Controllers/   MVC + BotApiController (/api/bot)
Services/      Domain logic, workers, DatabaseSchemaInitializer, seeders
Models/        Entities + PoolManagerContext; Dtos under Models/Dtos/
Views/         Razor
wwwroot/js/    api-client.js (PoolApi), pool-table.js, page scripts
Helper/        AppPermissions, RoleNames, Jalali, SessionScheduleHelper
Middleware/    Tenant, subscription context, membership gate
Configuration/ Options classes
docs/          DEVELOPER.md + AGENT.md
```

---

## Auth / permissions

- Cookie scheme: `CustomAuth`
- Login: `AuthService` (MD5 passwords — legacy)
- SuperAdmin: all system perms, no company required, no `UserCompany` rows
- Permissions: `Helper/AppPermissions.cs` + DB `Permission`/`RolePermission`
- Attribute: `[RequirePermission(AppPermissions.…)]`

Key codes:
- SuperAdmin: `system.manage_clubs`, `system.manage_subscription_catalog`, `system.manage_bot_requests`
- Club: `club.manage_packages`, `club.manage_users`, `club.manage_subscription`, `club.manage_attendance`, …

---

## Domain map (tables)

### Org
`Company` ← `UserCompany` → `User`, `Role`, `Unit`

### Packages / classes
```
CompanyService (package)
  └─ ClassSchedule ─ ClassScheduleDay, ClassTeacher
UserCompanyService (enrollment)
  ├─ UserSession (attendance marks)
  └─ UserPayment (ledger; Sum(Amount)<0 => debt)
```

`DayOfWeek` ints match .NET/JS (`0=Sun … 6=Sat`). Persian UI lists Saturday first (`v:6`).

### Money
`Credit` (+ `CreditDetail` → `BuffetItem`), banks/paid types/type services/discount sites  
`DebtPaymentRequest` for member receipt → staff approve

### SaaS
`CompanySubscription` (1:1 company): `MembershipBalance`, `SmsBalance`, `HasChat`, `HasBot`  
Catalog: `SubscriptionCatalogItem`, packages, base pricing  
Worker: `SubscriptionDailyWorker`

### Bots (PoolManager)
- `CompanyBotSetup` (PK `CompanyId`): Mode OwnToken/System/Custom; Status; `SocialBotId`
- `SystemBotSetting`: multi-row token registry; clubs only see `IsEnabled && Token!=''`

### Bots (SocialBots DB — separate connection)
`Bot`, `BotUser`, `BotCommand`, …  
Upsert via `ISocialBotsApp.UpsertBotAsync(..., externalKey)`  
Inbound club API: `/api/bot/*` with `X-Api-Key`

---

## Critical flows

| Flow | Entry points |
|------|----------------|
| Package CRUD | `CompanyServiceController` + `companyservice.js` |
| Session dates | `SessionScheduleHelper` + `CompanyServiceService.ResolveDates` |
| My classes / debt pay | `MemberClassesService`, `MyClassesController` |
| Debtors | `DebtorService` (GroupBy payments then users) |
| Attendance | `AttendanceService` |
| Bot setup (club) | `Subscription/BotToken` + `CompanyBotSetupService` |
| System bots (admin) | `SystemBotController` + `system-bot-admin.js` |
| Notify | `ClubNotifyService` → SMS and/or SocialBots send |
| Bot menus | SocialBots `UpdateHandlerService` + HttpCall commands to ClubApiBaseUrl |

### System bot modes (club)
1. Own token → `pool:{companyId}`
2. System → pick enabled `SystemBotSetting` → `pool:system:{id}`; messages prefixed with club name
3. Custom request → SuperAdmin `/BotRequest` fulfill

---

## Complex query notes (do not “simplify” blindly)

**Debtors:**  
`UserPayments` grouped by `UserCompanyServiceId`, `Balance = Sum(Amount)`, keep `< 0`, then load enrollments and group by `UserId`. Debt display = `-Balance`.

**Member classes:**  
Heavy Includes (schedule/days/teachers/sessions) + separate aggregates for credits, payment balance, pending debt requests.

**Session planning:**  
Scan calendar from start for matching `DayOfWeek` until N sessions (`MaxDateScanDays=800`), or weekly step if no days.

**Send target:**  
System mode prefers stored `SocialBotId` if still linked to an **enabled** `SystemBotSetting`; else fallback. Never blast all system bots.

**Bot double-reply root cause:**  
Two active `Bot` rows sharing one Token, or two processes polling the same token (local + prod). Mitigations in `BotPollingService` (unique token) and `UpsertBotAsync` (deactivate dupes).

---

## Frontend conventions

- `PoolApi.post(url, data)` wraps `{ type, data }`
- `PoolTable.createTable` — client paging default 15
- Filters usually: load full list → filter in memory (see User / CompanyService)
- Jalali: MDS PersianDateTimePicker + `PoolApi.formatDate`
- RTL layout / IRANSans — don’t switch to LTR stacks

---

## Config

| Key | Purpose |
|-----|---------|
| `ConnectionStrings:DefaultConnection` | PoolManager |
| `ConnectionStrings:SocialBots` | SocialBots DB (required for bots) |
| `BotPolling:Enabled` | Local long-poll |
| `BotApi:ApiKey` | `/api/bot` |
| `SocialBots:ClubApiBaseUrl` | Base URL bots call back into pool |
| `Chat:*` | Optional external chat |
| `Subscription:DefaultDailyDeductionRate` | Daily burn default |

`appsettings.Development.json` may point to a **local** SQL instance while base/Production points to remote — check environment before debugging data.

---

## Schema / ops

- `DatabaseSchemaInitializer.ApplyAllUpdatesAsync` on startup
- CLI: `--update-database`, `--reset-db`, `--backfill-chat`, `--set-password=…`, `--add-club-admin=…`
- New tables/columns: add named step in `MigrationSteps` array (idempotent)

---

## Where to edit for common tasks

| Task | Touch |
|------|--------|
| New permission | `AppPermissions` + `PermissionSeeder` + role maps |
| New admin list page | Controller + Service + View + `wwwroot/js/*.js` using PoolTable |
| Package date rules | `CompanyServiceService`, `SessionScheduleHelper`, `companyservice.js` |
| Bot commands seed | SocialBots `DbSeeder.EnsureDefaultClubCommandsAsync` (no EF `StringComparison` in IQueryable) |
| System bot registry | `CompanyBotSetupService`, `SystemBotController`, `system-bot-admin.js` |
| Outbound notify | `ClubNotifyService`, `ResolveSendTargetAsync` |

---

## Recent domain decisions (keep current)

- Package end date: disabled; derived from sessions + class days (or duration if no sessions)
- Duration days: disabled when session count > 0
- CompanyService Index: client filter (name/status/kind) + PoolTable paging
- SystemBot: multi-token list + enable toggle; clubs see active only
- Bot upsert/polling: dedupe by token to prevent double replies

---

*Companion: `docs/DEVELOPER.md`. Update both when this summary drifts from code.*


## Club domains and subdomains

- SuperAdmin can set multiple full hostnames in Company create/edit (one per line), e.g. `club.example.ir` and `myclub.ir`. Empty domains keep the shared-host workflow.
- `CompanyDomain` stores normalized lowercase IDN ASCII hostnames; Host is the primary key, globally unique even for inactive clubs. No automatic www aliases or wildcard matching.
- `CompanyHostMiddleware` resolves exact Request.Host matches before authentication; unknown or inactive club hosts return 404. `CompanyTenantMiddleware` rejects an authenticated club session belonging to another host tenant, including Auth endpoints. SuperAdmin retains system access.
- Login company lists, pending company selection, and company switching are restricted to the host tenant. On shared hosts the existing multi-company workflow remains available.
- Configure `Tenancy:SharedHosts` (JSON array, or `Tenancy__SharedHosts__0`, etc.). Defaults: `poolmanager.bamdad.co`, `localhost`, `127.0.0.1`, `::1`. Explicit configuration replaces defaults. Shared hosts cannot be assigned to clubs.
- Deployment: point each domain/subdomain DNS at the server, configure the web-server/reverse-proxy host binding and TLS certificate, and preserve the original Host header. Do not configure a shared cookie Domain; logins on different hostnames are independent. If AllowedHosts is restricted, include all permitted hosts there too.
- Schema startup step `CompanyDomain.Create` adds the table/index idempotently; no EF migration is required. DNS, TLS and server bindings are managed outside the application. No automatic domain ownership verification or certificate provisioning is performed.


## Repository layout

- `src/pool/`: application source and application-local docs.
- `tests/`: reserved for future tests; currently empty.
- `pool.sln`: repository-root solution with src/tests solution folders.
