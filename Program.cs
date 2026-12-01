using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using DemoCrm.Components;
using DemoCrm.Data;
using DemoCrm.Models;
using DemoCrm.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// appsettings.json is used locally; appsettings.Production.json supplies the
// /app/data path when the application runs in Docker.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=crm.db;Foreign Keys=True";

// Ensure the folder containing the SQLite file exists, even when a fresh
// Docker volume has just been mounted at /app/data.
var databasePath = new SqliteConnectionStringBuilder(connectionString).DataSource;
var databaseDirectory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
if (!string.IsNullOrEmpty(databaseDirectory))
{
    Directory.CreateDirectory(databaseDirectory);
}

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));

// Accept X-Forwarded-* headers from the local reverse proxy so HTTPS cookie
// policies and redirects behave correctly behind Caddy/Cloudflare.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Cookie authentication backed by the local AppUser table.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/account/login";
        options.LogoutPath = "/account/login";
        options.AccessDeniedPath = "/account/login";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var path = context.Request.Path.Value ?? string.Empty;

        // Bypass static assets so a single Blazor page load does not consume the quota.
        if (path.StartsWith("/_framework/", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/_content/", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/css/", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/js/", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("/lib/", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".css", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".js", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".ico", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".woff2", StringComparison.OrdinalIgnoreCase))
        {
            return RateLimitPartition.GetNoLimiter("static");
        }

        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        return RateLimitPartition.GetFixedWindowLimiter(clientIp, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromSeconds(20),
            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
            QueueLimit = 0,
            AutoReplenishment = true
        });
    });

    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        double retryAfterSeconds = 20;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            retryAfterSeconds = Math.Ceiling(retryAfter.TotalSeconds);
            if (retryAfterSeconds < 1)
            {
                retryAfterSeconds = 20;
            }
        }

        context.HttpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString("0", CultureInfo.InvariantCulture);
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";

        var clientIp = context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var logger = context.HttpContext.RequestServices
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("RateLimiting");
        logger.LogWarning("Rate limit exceeded for IP {ClientIp} on {Method} {Path}",
            clientIp,
            context.HttpContext.Request.Method,
            context.HttpContext.Request.Path);

        await context.HttpContext.Response.WriteAsync(
            "Too many requests from your IP address. Please wait 20 seconds before trying again.",
            cancellationToken);
    };
});
builder.Services.AddCascadingAuthenticationState();

// A concrete culture is required so currency formatting (e.g. "C2") emits a
// real symbol instead of the invariant-culture placeholder "¤" in Docker.
builder.Services.Configure<RequestLocalizationOptions>(options =>
{
    var supportedCultures = new[] { new CultureInfo("en-US") };
    options.DefaultRequestCulture = new RequestCulture("en-US");
    options.SupportedCultures = supportedCultures;
    options.SupportedUICultures = supportedCultures;
});

builder.Services.AddScoped<PasswordHasher<AppUser>>();

builder.Services.AddScoped<ICrmService, CrmService>();
builder.Services.AddScoped<StoreCartService>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IOtpService, OtpService>();
builder.Services.AddSingleton<DailyDatabaseResetService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<DailyDatabaseResetService>());

if (builder.Environment.IsProduction())
{
    // Keys sit on the persistent crm_data volume so auth cookies survive restarts.
    Directory.CreateDirectory("/app/data/keys");
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo("/app/data/keys"));
}
else
{
    var localKeysDirectory = Path.Combine(builder.Environment.ContentRootPath, ".data", "keys");
    Directory.CreateDirectory(localKeysDirectory);
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(new DirectoryInfo(localKeysDirectory));
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// The production admin password must be supplied explicitly; the well-known
// development fallback is never used once deployed.
var adminInitialPassword = builder.Configuration["ADMIN_INITIAL_PASSWORD"];
if (string.IsNullOrWhiteSpace(adminInitialPassword) && builder.Environment.IsDevelopment())
{
    adminInitialPassword = "Admin123!";
}

// Apply pending migrations before seeding, so a new volume is ready to serve.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var cancellationToken = app.Lifetime.ApplicationStopping;

    await dbContext.Database.MigrateAsync(cancellationToken);
    await DbSeeder.SeedAsync(dbContext, cancellationToken, adminInitialPassword);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseForwardedHeaders();
app.UseRateLimiter();
app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseRequestLocalization();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// The /account/* paths belong to the POST handlers below. Blazor page routes
// accept every HTTP method, so serving the forms at those same URLs would make
// POSTs ambiguous (HTTP 500). Redirect GETs to the actual page routes instead.
app.MapGet("/account/login", (HttpContext context) =>
    Results.Redirect("/login" + context.Request.QueryString));
app.MapGet("/account/register", (HttpContext context) =>
    Results.Redirect("/register" + context.Request.QueryString));

// Auth cookies must be written from normal HTTP requests: a Blazor circuit
// starts after the response headers have already been sent.
app.MapPost("/account/login", async (
    HttpContext context,
    ApplicationDbContext db,
    PasswordHasher<AppUser> passwordHasher) =>
{
    var email = context.Request.Form["Email"].ToString().Trim().ToLowerInvariant();
    var password = context.Request.Form["Password"].ToString();

    var user = string.IsNullOrEmpty(email)
        ? null
        : await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, context.RequestAborted);

    if (user is null ||
        passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
    {
        return Results.Redirect("/login?error=true");
    }

    await SignInAsync(context, user);
    return Results.Redirect("/dashboard");
}).AllowAnonymous();

app.MapPost("/account/register", async (
    HttpContext context,
    ApplicationDbContext db,
    PasswordHasher<AppUser> passwordHasher,
    IOtpService otpService) =>
{
    var fullName = context.Request.Form["FullName"].ToString().Trim();
    var email = context.Request.Form["Email"].ToString().Trim().ToLowerInvariant();
    var password = context.Request.Form["Password"].ToString();
    var otp = context.Request.Form["Otp"].ToString().Trim();

    if (string.IsNullOrWhiteSpace(fullName) || fullName.Length > 100 ||
        !new EmailAddressAttribute().IsValid(email) ||
        password.Length is < 6 or > 100)
    {
        return Results.Redirect("/register?error=invalid");
    }

    if (await db.Users.AnyAsync(u => u.Email == email, context.RequestAborted))
    {
        return Results.Redirect("/register?error=duplicate");
    }

    if (string.IsNullOrWhiteSpace(otp) || !otpService.VerifyAndConsumeOtp(email, otp))
    {
        var redirect = "/register?error=otp"
            + $"&email={Uri.EscapeDataString(email)}"
            + $"&fullName={Uri.EscapeDataString(fullName)}";
        return Results.Redirect(redirect);
    }

    var user = new AppUser
    {
        FullName = fullName,
        Email = email,
        CreatedAtUtc = DateTime.UtcNow
    };
    user.PasswordHash = passwordHasher.HashPassword(user, password);

    db.Users.Add(user);
    await db.SaveChangesAsync(context.RequestAborted);

    await SignInAsync(context, user);
    return Results.Redirect("/dashboard");
}).AllowAnonymous();

app.MapPost("/account/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
});

// Authenticated CSV downloads. Rows are streamed straight to the response so
// large datasets never need to be buffered in memory.
app.MapGet("/api/export/contacts.csv", async (HttpContext context, ApplicationDbContext db) =>
{
    var contacts = await db.Contacts
        .AsNoTracking()
        .Include(c => c.Company)
        .OrderBy(c => c.LastName)
        .ThenBy(c => c.FirstName)
        .ToListAsync(context.RequestAborted);

    var rows = contacts.Select(c => new[]
    {
        c.FirstName,
        c.LastName,
        c.Email ?? string.Empty,
        c.Phone ?? string.Empty,
        c.JobTitle ?? string.Empty,
        c.Company?.Name ?? string.Empty
    });

    await WriteCsvAsync(
        context,
        "contacts.csv",
        "FirstName,LastName,Email,Phone,JobTitle,CompanyName",
        rows,
        context.RequestAborted);
}).RequireAuthorization();

app.MapGet("/api/export/companies.csv", async (HttpContext context, ApplicationDbContext db) =>
{
    var companies = await db.Companies
        .AsNoTracking()
        .OrderBy(c => c.Name)
        .ToListAsync(context.RequestAborted);

    var rows = companies.Select(c => new[]
    {
        c.Name,
        c.Industry ?? string.Empty,
        c.Website ?? string.Empty,
        c.Phone ?? string.Empty,
        c.Address ?? string.Empty
    });

    await WriteCsvAsync(
        context,
        "companies.csv",
        "Name,Industry,Website,Phone,Address",
        rows,
        context.RequestAborted);
}).RequireAuthorization();

app.MapGet("/api/export/deals.csv", async (HttpContext context, ApplicationDbContext db) =>
{
    var deals = await db.Deals
        .AsNoTracking()
        .Include(d => d.Company)
        .Include(d => d.Contact)
        .OrderByDescending(d => d.CreatedAtUtc)
        .ToListAsync(context.RequestAborted);

    var rows = deals.Select(d => new[]
    {
        d.Title,
        d.Amount.ToString("F2", CultureInfo.InvariantCulture),
        d.EstimatedCost.ToString("F2", CultureInfo.InvariantCulture),
        d.GrossProfit.ToString("F2", CultureInfo.InvariantCulture),
        d.MarginPercentage.ToString("F1", CultureInfo.InvariantCulture),
        d.Stage.ToString(),
        d.ExpectedCloseDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? string.Empty,
        d.Company?.Name ?? string.Empty,
        d.Contact is null ? string.Empty : $"{d.Contact.FirstName} {d.Contact.LastName}".Trim()
    });

    await WriteCsvAsync(
        context,
        "deals.csv",
        "Title,Amount,EstimatedCost,GrossProfit,MarginPercentage,Stage,ExpectedCloseDate,CompanyName,ContactName",
        rows,
        context.RequestAborted);
}).RequireAuthorization();

app.MapGet("/api/export/sales-records.csv", async (HttpContext context, ApplicationDbContext db) =>
{
    var items = await db.DealItems
        .AsNoTracking()
        .Include(i => i.Deal)
            .ThenInclude(d => d.Company)
        .Include(i => i.Product)
            .ThenInclude(p => p.ProductGroup)
        .OrderByDescending(i => i.Deal.PurchaseDate)
        .ThenByDescending(i => i.Id)
        .ToListAsync(context.RequestAborted);

    var rows = items.Select(i => new[]
    {
        i.Deal.PurchaseOrderNumber,
        i.Deal.PurchaseDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        i.Deal.Company?.Name ?? string.Empty,
        $"{i.Product.ItemCode} - {i.Product.Name}",
        i.Product.ProductGroup?.GroupCode ?? string.Empty,
        i.Quantity.ToString(CultureInfo.InvariantCulture),
        i.UnitCost.ToString("F2", CultureInfo.InvariantCulture),
        i.UnitSalePrice.ToString("F2", CultureInfo.InvariantCulture),
        i.TotalCost.ToString("F2", CultureInfo.InvariantCulture),
        i.TotalSalePrice.ToString("F2", CultureInfo.InvariantCulture)
    });

    await WriteCsvAsync(
        context,
        "sales-records.csv",
        "PurchaseOrderID,DateOfPurchase,CompanyName,ProductItemID,ProductGroupID,ProductQuantity,ProductCostEach,ProductSalePriceEach,TotalCost,TotalSalePrice",
        rows,
        context.RequestAborted);
}).RequireAuthorization();

app.MapPost("/api/admin/reset-demo-db", async (
    DailyDatabaseResetService resetService,
    CancellationToken cancellationToken) =>
{
    await resetService.ResetDatabaseAsync(cancellationToken);
    return Results.Ok(new { message = "Demo database reset completed." });
}).RequireAuthorization("AdminOnly");

static async Task WriteCsvAsync(
    HttpContext context,
    string fileName,
    string header,
    IEnumerable<string[]> rows,
    CancellationToken ct)
{
    context.Response.ContentType = "text/csv; charset=utf-8";
    context.Response.Headers.ContentDisposition = $"attachment; filename=\"{fileName}\"";
    context.Response.Headers.CacheControl = "no-store";

    await using var writer = new StreamWriter(
        context.Response.Body,
        new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        leaveOpen: true);

    await writer.WriteLineAsync(header);
    foreach (var row in rows)
    {
        await writer.WriteLineAsync(string.Join(',', row.Select(CsvFormat.Escape)));
    }

    await writer.FlushAsync(ct);
}

static async Task SignInAsync(HttpContext context, AppUser user)
{
    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Name, user.FullName),
        new(ClaimTypes.Email, user.Email),
        new(ClaimTypes.GivenName, user.FullName),
        new(ClaimTypes.Role, user.Role.ToString())
    };

    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await context.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity),
        new AuthenticationProperties { IsPersistent = true });
}

app.Run();
