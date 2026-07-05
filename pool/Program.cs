using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(10);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<BankService>();
builder.Services.AddScoped<PaidTypeService>();
builder.Services.AddScoped<DiscountSiteService>();
builder.Services.AddScoped<TypeServiceService>();
builder.Services.AddScoped<CompanyServiceService>();
builder.Services.AddScoped<CreditService>();
builder.Services.AddScoped<MemberService>();
builder.Services.AddScoped<UserSessionService>();
builder.Services.AddScoped<ClassScheduleService>();
builder.Services.AddScoped<AttendanceService>();
builder.Services.AddScoped<ClassOverviewService>();
builder.Services.AddScoped<IncomeReportService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<BuffetItemService>();

builder.Services.AddDbContext<PoolManagerContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 👇 اضافه کردن Cookie Authentication
builder.Services.AddAuthentication("CustomAuth")
    .AddCookie("CustomAuth", options =>
    {
        options.LoginPath = "/Auth/Login";
        options.AccessDeniedPath = "/Auth/AccessDenied";
        options.LogoutPath = "/Auth/Logout";
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
    });

// 👇 اضافه کردن Authorization + Policy مخصوص Admin
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireAssertion(ctx => AdminClaims.IsAdmin(ctx.User)));
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PoolManagerContext>();
    var schemaLogger = scope.ServiceProvider.GetService<ILoggerFactory>()?
        .CreateLogger("DatabaseSchemaInitializer");
    await DatabaseSchemaInitializer.EnsureCustomerSessionsSchemaAsync(db, schemaLogger);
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

app.UseRouting();

app.UseSession();

app.UseAuthentication(); 
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}");

app.Run();
