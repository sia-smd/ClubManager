# ClubManager (pool) — راهنمای توسعه‌دهنده

> سند فنی برای developer. مسیر پروژه: `E:\pool\ClubManager\src\pool`
> SocialBots embed: `E:\SocialBots\bots\src\SocialBots.Infrastructure`  
> هر تغییر معماری / دامنه / جدول / قرارداد API باید این فایل را هم به‌روز کند.

---

## ۱. این پروژه چیست؟

سامانهٔ مدیریت باشگاه/استخر (RTL فارسی):

- مدیریت اعضا، پکیج کلاس، حضور و غیاب، درآمد/بوفه، بدهکاران
- اشتراک SaaS باشگاه (روزانه / پیامک / چت / ربات)
- ربات بله/تلگرام (از طریق SocialBots embed)

**استک:** ASP.NET Core 9 · MVC/Razor · EF Core 9 · SQL Server · Cookie Auth · Bootstrap RTL · IRANSans

**پورت لوکال:** `http://localhost:5053`  
**پروداکشن:** `https://poolmanager.bamdad.co`

---

## ۲. نقشه پوشه‌ها

| مسیر | نقش |
|------|-----|
| `Controllers/` | MVC + API ربات (`BotApiController` → `/api/bot`) |
| `Services/` | منطق دامنه، seed، worker، `DatabaseSchemaInitializer` |
| `Models/` | Entityها + `PoolManagerContext`؛ DTOها در `Models/Dtos/` |
| `Views/` | Razor |
| `wwwroot/js/` | `api-client.js` (`PoolApi`)، `pool-table.js`، اسکریپت صفحات |
| `Helper/` | دسترسی‌ها، نقش‌ها، جلالی، exceptionهای کاربرپسند |
| `Configuration/` | Options (`SocialBots`, `BotApi`, Chat, Subscription) |
| `Middleware/` | Tenant، اشتراک، MembershipGate |
| `docs/` | همین مستندات |

---

## ۳. احراز هویت و دسترسی

### Cookie
- Scheme: `CustomAuth` (`Program.cs`)
- Login: `/Auth/Login` — `AuthService`
- رمز: MD5 (`PasswordHasher`) — میراث قدیمی؛ برای کاربران جدید هم همان است

### Claims مهم
- `NameIdentifier` = UserId
- `CompanyId` / `CompanyName`
- `UserRole`
- چند claim از نوع `Permission` (= کدهای `AppPermissions`)

### SuperAdmin
- `Users.IsSuperAdmin` یا نقش SuperAdmin
- بدون `CompanyId` کار می‌کند
- نباید `UserCompany` داشته باشد (`SuperAdminGuard`)

### Permission
- کدها: `Helper/AppPermissions.cs` (مثل `club.manage_packages`, `system.manage_bot_requests`)
- جداول: `Permission`, `RolePermission` — seed با `PermissionSeeder`
- اتریبیوت: `[RequirePermission(AppPermissions.X)]` → policy `perm:{code}`

### نقش‌های سیستمی
`Admin`, `Member`, `Coach`, `Staff`, `SuperAdmin` — `Helper/RoleNames.cs`

---

## ۴. Multi-tenancy

کلید مستأجر: **`CompanyId`** روی cookie و تقریباً همه جداول باشگاهی.

```
User ──< UserCompany >── Company
              │
           Role, Unit
```

Middlewareها (`Program.cs` pipeline):
1. `CompanyTenantMiddleware` — عضویت فعال در شرکت cookie
2. `SubscriptionContextMiddleware` — پر کردن `CompanySubscriptionAccessor` (HasBot/HasSms/HasChat)
3. `MembershipGateMiddleware` — اگر موجودی عضویت تمام شده → هدایت به صفحه اشتراک

---

## ۵. مدل داده و روابط

### ۵.۱ سازمان

```
Company (باشگاه)
User (کاربر سراسری؛ IsSuperAdmin)
Role / Unit
UserCompany (عضویت کاربر در باشگاه + نقش + واحد)
```

### ۵.۲ پکیج و کلاس

```
Company 1──* CompanyService (پکیج)
CompanyService 1──1 ClassSchedule
ClassSchedule 1──* ClassScheduleDay (DayOfWeek: 0=یکشنبه … 6=شنبه)
ClassSchedule 1──* ClassTeacher (User مربی + StartDate/EndDate)

User *──* CompanyService  via UserCompanyService (ثبت‌نام)
UserCompanyService 1──* UserSession (جلسات برنامه‌ریزی‌شده + IsAttended)
UserCompanyService 1──* UserPayment (دفتر حساب؛ Balance = SUM(Amount))
```

**نکته پکیج جلسه‌ای:**  
`EndDate` و `DurationDays` از روی `StartDate` + تعداد جلسه + روزهای برگزاری محاسبه می‌شود (`SessionScheduleHelper.BuildSessionDates` + UI در `companyservice.js`).

**قفل ساختار:** اگر پکیج خریدار داشته باشد (`IsStructureLocked`) فقط نام/قیمت قابل ویرایش است.

### ۵.۳ درآمد و بوفه

```
Credit (درآمد) → Bank, PaidType, TypeService, DiscountSite
Credit → CustomerUser?, UserCompanyService?
Credit 1──* CreditDetail → BuffetItem
```

### ۵.۴ بدهی

```
UserPayment.Amount  (مثبت = پرداخت/شارژ، منفی = بدهی)
SUM(Amount) < 0  ⇒ بدهکار روی آن ثبت‌نام

DebtPaymentRequest  (عضو فیش می‌دهد → پرسنل تأیید → ممکن است Credit بسازد)
Trigger: TR_UserPayment_RecalcTotal روی UserPayment
```

### ۵.۵ اشتراک SaaS باشگاه

```
SubscriptionCatalogItem / SubscriptionPackage / SubscriptionBasePricing
Company 1──1 CompanySubscription
  - MembershipBalance (روز)
  - DailyDeductionRate
  - SmsBalance
  - HasChat / HasBot
CompanyMembershipDeduction, CompanySmsLog, CompanySubscriptionPurchase
```

Worker: `SubscriptionDailyWorker` — کسر روزانه عضویت.

### ۵.۶ ربات

**PoolManager DB:**
```
CompanyBotSetup (PK=CompanyId)
  Mode: OwnToken=1 | System=2 | Custom=3
  Status: NotConfigured | Active | PendingCustom | Rejected
  SocialBotId → GUID در دیتابیس SocialBots

SystemBotSetting (چند ردیف؛ IsEnabled)
  فقط ردیف‌های فعال به باشگاه‌ها نشان داده می‌شوند
```

**SocialBots DB (جدا):**
```
Bot (Token, Platform, ExternalKey, IsActive)
BotUser, BotCommand, ActivityLog, Tenant, …
```

**ExternalKey قرارداد:**
| کلید | معنی |
|------|------|
| `pool:{companyId}` | توکن اختصاصی باشگاه |
| `pool:system:{settingId}` | یک توکن سامانه |
| `pool:system` | سازگاری قدیمی |

**قانون حیاتی:** یک Token نباید دو ردیف `IsActive` داشته باشد — در غیر این صورت polling دوبار جواب می‌دهد.  
`BotPollingService` فقط یک ردیف per Token را poll می‌کند؛ `UpsertBotAsync` تکراری هم‌توکن را غیرفعال می‌کند.

---

## ۶. جریان‌های مهم دامنه

### ۶.۱ ساخت پکیج جلسه‌ای
1. UI: شروع + جلسه + روزها → پایان خودکار (disabled)
2. `CompanyServiceService.ResolveDates` → `SessionScheduleHelper`
3. ذخیره schedule + معلمان

### ۶.۲ ثبت‌نام عضو روی پکیج
`CreditService` / مسیرهای ثبت درآمد معمولاً `UserCompanyService` + `UserPayment` + اختیاری `UserSession` می‌سازند.

تولید جلسات: `UserSessionService.Generate…` با `BuildSessionDates` یا `BuildSessionDatesInRange`.

### ۶.۳ حضور و غیاب
`AttendanceService` — لیست کلاس‌های امروز + علامت روی `UserSession.IsAttended`.

### ۶.۴ بدهکاران
`DebtorService.GetDebtorsAsync`:
1. GroupBy `UserCompanyServiceId` روی `UserPayment` → `Balance = Sum(Amount)`
2. فیلتر `Balance < 0`
3. بارگذاری enrollments + GroupBy کاربر

### ۶.۵ ربات باشگاه (۳ حالت)
1. **توکن خودم** → Upsert با `pool:{companyId}`
2. **ربات سامانه** → انتخاب از `SystemBotSetting`های `IsEnabled` → `pool:system:{id}`
3. **درخواست اختصاصی** → Pending → SuperAdmin در `/BotRequest` fulfill می‌کند

ارسال پیام پنل: `ClubNotifyService` → `ResolveSendTargetAsync`  
اگر Mode=System → پیشوند نام باشگاه روی متن.

### ۶.۶ API ورودی ربات (`/api/bot`)
`BotApiController` + هدر `X-Api-Key` (`BotApi:ApiKey`):
- debt, attendance, my-classes, available-classes
- دستورهای SocialBots HttpCall به همین endpointها می‌زنند (`DbSeeder.EnsureDefaultClubCommandsAsync`)

---

## ۷. کوئری‌ها و منطق‌های پیچیده

### ۷.۱ بدهکاران (`DebtorService`)

```csharp
// مرحله ۱: مانده هر ثبت‌نام
UserPayments
  .Where(شرکت)
  .GroupBy(UserCompanyServiceId)
  .Select(Balance = Sum(Amount))
  .Where(Balance < 0)

// مرحله ۲: تجمیع per User
enrollments.GroupBy(UserId) → TotalDebt = sum(|Balance|)
```

معنی Amount: مجموع منفی = بدهی. مقدار بدهی نمایشی = `-Balance`.

### ۷.۲ کلاس‌های من (`MemberClassesService.GetMyEnrollmentsAsync`)

شامل Include عمیق:
`CompanyService → ClassSchedule → Days + ClassTeachers → User` و `UserSessions`

سپس سه کوئری موازی منطقی:
- آخرین `Credit` هر enrollment
- `Sum(UserPayment)` هر enrollment
- `DebtPaymentRequest` Pending

مرتب‌سازی با `EnrollmentStatus.ListSortRank`.

### ۷.۳ تاریخ جلسات (`SessionScheduleHelper`)

```text
اگر روز کلاس تعریف شده:
  از StartDate جلو برو؛ هر روزی که DayOfWeek ∈ classDays → یک جلسه
  تا sessionCount تا یا MaxDateScanDays=800

اگر روز تعریف نشده:
  هر جلسه = Start + i*7 روز
```

### ۷.۴ ResolveSendTarget (ربات)

```text
اگر Mode=System:
  اگر SocialBotId هنوز به SystemBotSetting فعال وصل است → همان GUID
  وگرنه اولین سامانه فعال / EnsureSystemBot
  PrefixClubName = true
وگرنه:
  SocialBotId باشگاه یا bots با ExternalKey=pool:{companyId}
```

### ۷.۵ Schema بدون EF Migration کلاسیک

`DatabaseSchemaInitializer.MigrationSteps` — SQL خام idempotent (`IF NOT EXISTS`).  
استارت اپ: `EnsureCreated` + اجرای steps + seed.

CLI مفید:
- `--update-database`
- `--reset-db`
- `--backfill-chat --companyId=N`
- `--set-password=LOGIN:PASS`
- `--add-club-admin=MOBILE:PASS[:COMPANY_ID]`

---

## ۸. فرانت‌اند

| قطعه | فایل | کار |
|------|------|-----|
| `PoolApi.post` | `wwwroot/js/api-client.js` | بدنه `{ type:'success', data }`، loader، sanitize پیام |
| `PoolTable` | `wwwroot/js/pool-table.js` | جدول + pagination کلاینتی (۱۵ تایی) |
| تاریخ جلالی | MDS DatePicker | پکیج، معلم، … |
| الگوی فیلتر | مثل `user.js` / `companyservice.js` | لود کامل → فیلتر حافظه |

کنترلرها معمولاً `BaseController.TryApiAsync` برمی‌گردانند (`ApiResult`).

---

## ۹. تنظیمات (`appsettings*.json`)

| کلید | معنی |
|------|------|
| `ConnectionStrings:DefaultConnection` | DB PoolManager |
| `ConnectionStrings:SocialBots` | DB SocialBots (اجباری برای ربات) |
| `SocialBots:Enabled` / `ClubApiBaseUrl` | embed + آدرس API باشگاه برای دستورات ربات |
| `BotPolling:Enabled` | long-poll لوکال؛ در prod با webhook معمولاً false |
| `BotApi:ApiKey` | کلید `/api/bot` |
| `Chat:*` | چت خارجی اختیاری |
| `Subscription:DefaultDailyDeductionRate` | نرخ پیش‌فرض کسر روزانه |

**Development** معمولاً SQL لوکال (`DESKTOP-…`)؛ **Production**/پیش‌فرض ممکن است سرور `185.13…` باشد — مواظب باش کدام env را Run می‌کنی.

---

## ۱۰. تله‌های شناخته‌شده

1. **جواب دوبل ربات:** دو `Bot` فعال با یک Token، یا همزمان pool لوکال + سرور با `BotPolling` روی یک توکن.
2. **پیام خطای عمومی:** `BaseController.IsTechnicalMessage` / sanitize در `api-client.js` — پیام فارسی کسب‌وکاری نباید سانسور شود.
3. **EF + `StringComparison`:** داخل `IQueryable` ممنوع؛ اول `ToList` بعد مقایسه (مثل `DbSeeder.EnsureMenuAndHelpAsync`).
4. **قفل فایل بیلد:** قبل از build، `pool.exe` را Stop کن.
5. **SystemBotSetting:** جدول چندردیفی با IDENTITY؛ مایگریشن باید EnsureExists داشته باشد.
6. **فیلد پایان پکیج جلسه‌ای:** همیشه محاسبه شود؛ UI disabled.

---

## ۱۱. سرویس‌های کلیدی (مرجع سریع)

| سرویس | مسئولیت |
|--------|---------|
| `AuthService` | لاگین و claims |
| `CompanyServiceService` | پکیج‌ها + ResolveDates |
| `ClassScheduleService` | برنامه و روزها |
| `UserSessionService` | ساخت جلسات |
| `AttendanceService` | حضور |
| `MemberClassesService` | پنل عضو |
| `BotClassesService` | پاسخ‌های کلاس ربات |
| `CreditService` | درآمد/بوفه |
| `DebtorService` | بدهکاران + اطلاع‌رسانی |
| `CompanySubscriptionService` | اشتراک باشگاه |
| `CompanyBotSetupService` | راه‌اندازی ربات |
| `ClubNotifyService` | SMS/ربات خروج |
| `DatabaseSchemaInitializer` | اسکمای SQL |

---

## ۱۲. تست دستی پیشنهادی بعد از تغییر

- [ ] لاگین Admin باشگاه + SuperAdmin
- [ ] CRUD پکیج جلسه‌ای (پایان خودکار)
- [ ] ثبت‌نام / حضور / بدهی
- [ ] SystemBot: لیست، فعال/غیرفعال، انتخاب در باشگاه
- [ ] یک پیام در بله → فقط **یک** جواب
- [ ] بیلد بدون قفل DLL

---

*آخرین به‌روزرسانی محتوایی مرتبط با: پکیج‌های جلسه‌ای، SystemBot چندتوکنی، dedupe polling ربات، فیلتر/pagination پکیج‌ها.*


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
