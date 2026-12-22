using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using pool.Configuration;
using pool.Helper;
using pool.Models;
using pool.Services;
using pool.Services.Chat;
using SocialBots.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

var dataSource = System.Text.RegularExpressions.Regex.Match(
    connectionString, @"Data Source=([^;]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
var catalog = System.Text.RegularExpressions.Regex.Match(
    connectionString, @"Initial Catalog=([^;]+)", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
Console.WriteLine($"[DB] Environment={builder.Environment.EnvironmentName}");
Console.WriteLine($"[DB] Data Source={dataSource.Groups[1].Value}");
Console.WriteLine($"[DB] Initial Catalog={catalog.Groups[1].Value}");

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(10);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<PermissionService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<BankService>();
builder.Services.AddScoped<PaidTypeService>();
builder.Services.AddScoped<DiscountSiteService>();
builder.Services.AddScoped<TypeServiceService>();
builder.Services.AddScoped<CompanyServiceService>();
builder.Services.AddScoped<CompanyAdminService>();
builder.Services.AddScoped<CompanyHostContext>();
builder.Services.AddScoped<CreditService>();
builder.Services.AddScoped<MemberService>();
builder.Services.AddScoped<UserSessionService>();
builder.Services.AddScoped<ClassScheduleService>();
builder.Services.AddScoped<AttendanceService>();
builder.Services.AddScoped<ClassOverviewService>();
builder.Services.AddScoped<MemberClassesService>();
builder.Services.AddScoped<BotClassesService>();
builder.Services.AddScoped<DebtPaymentService>();
builder.Services.AddScoped<DebtorService>();
builder.Services.AddScoped<ClubNotifyService>();
builder.Services.AddScoped<IncomeReportService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<RoleService>();
builder.Services.AddScoped<UnitService>();
builder.Services.AddScoped<BuffetItemService>();
builder.Services.AddScoped<CompanySubscriptionService>();
builder.Services.AddScoped<SubscriptionCatalogService>();
builder.Services.AddScoped<CompanyBotSetupService>();
builder.Services.AddScoped<CompanySubscriptionAccessor>();

builder.Services.Configure<ChatOptions>(builder.Configuration.GetSection(ChatOptions.SectionName));
builder.Services.Configure<SubscriptionOptions>(builder.Configuration.GetSection(SubscriptionOptions.SectionName));
builder.Services.Configure<BotApiOptions>(builder.Configuration.GetSection(BotApiOptions.SectionName));
builder.Services.Configure<SocialBotsOptions>(builder.Configuration.GetSection(SocialBotsOptions.SectionName));
builder.Services.AddHttpClient<ChatApiClient>();
builder.Services.AddSocialBotsEmbedded(builder.Configuration);
builder.Services.AddScoped<ChatIntegrationService>();
builder.Services.AddScoped<ChatClubProvisioningService>();

builder.Services.AddDbContext<PoolManagerContext>(options =>
    options.UseSqlServer(
        connectionString,
        sql => sql.CommandTimeout(120)));

// 👇 Cookie Authentication
builder.Services.AddAuthentication("CustomAuth")
    .AddCookie("CustomAuth", options =>
    {
        options.LoginPath = "/Auth/Login";
        options.AccessDeniedPath = "/Auth/AccessDenied";
        options.LogoutPath = "/Auth/Logout";
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
    });

builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    });

builder.Services.AddHostedService<SubscriptionDailyWorker>();
builder.Services.AddHostedService<ChatSyncRetryWorker>();

var app = builder.Build();

var resetDatabase = args.Contains("--reset-db", StringComparer.OrdinalIgnoreCase);

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PoolManagerContext>();
    var schemaLogger = scope.ServiceProvider.GetService<ILoggerFactory>()?
        .CreateLogger("DatabaseSchemaInitializer");

    await DatabaseSchemaInitializer.ApplyAllUpdatesAsync(db, schemaLogger);

    if (resetDatabase)
        await InitialDatabaseSeeder.ResetAndSeedAsync(db, schemaLogger);
    else if (!args.Contains("--update-database", StringComparer.OrdinalIgnoreCase))
        await InitialDatabaseSeeder.SeedIfEmptyAsync(db, schemaLogger);

    await InitialDatabaseSeeder.EnsureSystemRolesAndSuperAdminAsync(db, schemaLogger);
    await PermissionSeeder.EnsureSeededAsync(db, schemaLogger);
    await SuperAdminGuard.RemoveInvalidUserCompanyLinksAsync(db, schemaLogger);
    await SubscriptionCatalogSeeder.SeedIfEmptyAsync(db, schemaLogger);
}

await app.UseSocialBotsEmbeddedAsync();

if (args.Contains("--update-database", StringComparer.OrdinalIgnoreCase))
{
    Console.WriteLine("[DB] update-database completed successfully.");
    return;
}

if (args.Contains("--backfill-chat", StringComparer.OrdinalIgnoreCase))
{
    using var scope = app.Services.CreateScope();
    var provisioning = scope.ServiceProvider.GetRequiredService<ChatClubProvisioningService>();
    int? companyId = null;
    var companyArg = args.FirstOrDefault(a => a.StartsWith("--companyId=", StringComparison.OrdinalIgnoreCase));
    if (companyArg is not null && int.TryParse(companyArg.Split('=')[1], out var parsedCompany))
        companyId = parsedCompany;

    var result = companyId is int cid
        ? await provisioning.ProvisionCompanyAsync(cid)
        : await provisioning.ProvisionAllCompaniesAsync();
    Console.WriteLine($"[CHAT] Backfill result: {System.Text.Json.JsonSerializer.Serialize(result)}");
    return;
}

if (args.Contains("--seed-fake-credits"))
{
    var companyId = 1;
    var companyArg = args.FirstOrDefault(a => a.StartsWith("--companyId=", StringComparison.OrdinalIgnoreCase));
    if (companyArg is not null && int.TryParse(companyArg.Split('=')[1], out var parsed))
        companyId = parsed;

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<PoolManagerContext>();
    var count = await FakeCreditSeeder.SeedAsync(db, companyId);
    Console.WriteLine($"تعداد {count} رکورد فیک در Credit ثبت شد (شرکت {companyId}).");
    return;
}

var setPasswordArg = args.FirstOrDefault(a => a.StartsWith("--set-password=", StringComparison.OrdinalIgnoreCase));
if (setPasswordArg is not null)
{
    var payload = setPasswordArg["--set-password=".Length..];
    var separator = payload.IndexOf(':');
    if (separator <= 0 || separator >= payload.Length - 1)
    {
        Console.WriteLine("فرمت: --set-password=LOGIN_ID:NEW_PASSWORD");
        Console.WriteLine("مثال: --set-password=09937894484:09937894484");
        return;
    }

    var loginId = payload[..separator];
    var newPassword = payload[(separator + 1)..];

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<PoolManagerContext>();
    var logger = scope.ServiceProvider.GetService<ILoggerFactory>()?.CreateLogger("SetPassword");

    var updated = await AdminPasswordService.SetPasswordAsync(db, loginId, newPassword, logger);
    if (updated)
        Console.WriteLine($"رمز کاربر {loginId} با موفقیت تغییر کرد.");
    else
        Console.WriteLine($"کاربری با شناسه {loginId} پیدا نشد.");
    return;
}

    var addClubAdminArg = args.FirstOrDefault(a => a.StartsWith("--add-club-admin=", StringComparison.OrdinalIgnoreCase));
if (addClubAdminArg is not null)
{
    var payload = addClubAdminArg["--add-club-admin=".Length..];
    var parts = payload.Split(':', 3);
    if (parts.Length < 2)
    {
        Console.WriteLine("فرمت: --add-club-admin=MOBILE:PASSWORD[:COMPANY_ID]");
        Console.WriteLine("مثال: --add-club-admin=09124687185:09124687185:2");
        return;
    }

    var mobile = parts[0];
    var password = parts[1];
    int? companyId = null;
    if (parts.Length == 3 && int.TryParse(parts[2], out var parsedCompany) && parsedCompany > 0)
        companyId = parsedCompany;

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<PoolManagerContext>();
    var logger = scope.ServiceProvider.GetService<ILoggerFactory>()?.CreateLogger("ClubAdminProvisioner");

    var result = await ClubAdminProvisioner.EnsureClubAdminAsync(db, mobile, password, companyId, logger);
    Console.WriteLine($"[OK] Club admin ready: UserId={result.UserId}, CompanyId={result.CompanyId}, RoleId={result.RoleId}");
    Console.WriteLine($"[OK] Created={result.UserCreated}, PasswordUpdated={result.PasswordUpdated}, MembershipCreated={result.MembershipCreated}, MembershipReactivated={result.MembershipReactivated}");
    return;
}

// Middleware pipeline
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseHttpsRedirection();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseMiddleware<pool.Middleware.CompanyHostMiddleware>();

app.UseRouting();

app.UseSession();

app.UseAuthentication(); 
app.UseAuthorization();

app.UseMiddleware<pool.Middleware.CompanyTenantMiddleware>();
app.UseMiddleware<pool.Middleware.SubscriptionContextMiddleware>();
app.UseMiddleware<pool.Middleware.MembershipGateMiddleware>();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}");

app.MapSocialBotsWebhooks();

app.Run();
