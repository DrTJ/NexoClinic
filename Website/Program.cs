using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using RoyaClinic.DAL.Models;
using RoyaClinic.Website.Filters;
using RoyaClinic.Website.Authorization;
using RoyaClinic.Website.Services;
using RoyaClinic.Website.Services.Databases;
using Microsoft.AspNetCore.DataProtection;
using RoyaClinic.Website.Services.Gateways;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using RoyaClinic.Website.Middleware;
using RoyaClinic.DAL;

var builder = WebApplication.CreateBuilder(args);

// Dates are stored without a time zone on both databases, as the code has always assumed.
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// The database comes from the server's configuration until a super admin picks another one.
// See docs/CONFIGURATION.md.
var databaseFolder = Path.GetFullPath(builder.Configuration["Database:SettingsPath"] ?? Path.Combine("App_Data", "database"));
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var configuredDatabase = string.IsNullOrWhiteSpace(connectionString)
    ? null
    : new DatabaseConnection(
        DatabaseConnectionStore.ConfigurationId,
        "تنظیمات سرور",
        builder.Configuration.GetValue("Database:Provider", DatabaseProvider.SqlServer),
        connectionString);

// Encrypts the saved connections and the sign-in cookies. The keys must survive restarts.
builder.Services.AddDataProtection()
    .SetApplicationName("RoyaClinic")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(databaseFolder, "keys")));
builder.Services.AddSingleton(services => new DatabaseConnectionStore(
    Path.Combine(databaseFolder, "connections.json"),
    services.GetRequiredService<IDataProtectionProvider>(),
    configuredDatabase));

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key must be configured and at least 32 bytes long. See docs/CONFIGURATION.md.");
}

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    options.ModelMetadataDetailsProviders.Add(new RoyaClinic.Website.Helpers.PersianValidation());
    RoyaClinic.Website.Helpers.PersianValidation.Translate(options.ModelBindingMessageProvider);
    options.Filters.Add<ExcludeNavigationPropertiesAttribute>();
    options.Filters.Add<ClinicBoundaryFilter>();
    // Before the API checks the form (-2000), so that a blocked clinic gets the real reason.
    options.Filters.Add<SubscriptionFilter>(-3000);
});

// Add session support
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// Add API controllers
builder.Services.AddControllers();

// Add API versioning
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new Microsoft.AspNetCore.Mvc.ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
});

// Add Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Roya Clinic API",
        Version = "v1",
        Description = "API for Roya Clinic management system"
    });

    // Add JWT Bearer authentication to Swagger
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Enter your JWT token"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Add HttpContext accessor for audit logging
builder.Services.AddHttpContextAccessor();

// Decides whose records a request may see
builder.Services.AddScoped<ClinicScope>();

// Register audit interceptor
builder.Services.AddSingleton<AuditLogInterceptor>();

// Add Entity Framework with audit interceptor
builder.Services.AddDbContext<ClinicDataContext>((serviceProvider, options) =>
{
    var interceptor = serviceProvider.GetRequiredService<AuditLogInterceptor>();
    // Read for every request, so a change of database needs no restart.
    serviceProvider.GetRequiredService<DatabaseConnectionStore>().Active.Configure(options);
    options.AddInterceptors(interceptor);
});

// Register application services
builder.Services.AddScoped<AuditService>();

// Add Identity services
builder.Services.AddIdentity<AspNetUser, AspNetRole>(options =>
{
    // Password settings
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase = true;
    options.Password.RequiredLength = 6;
    options.Password.RequiredUniqueChars = 1;

    // Lockout settings
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // User settings
    options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ClinicDataContext>()
.AddDefaultTokenProviders()
.AddClaimsPrincipalFactory<DatabaseClaimsPrincipalFactory>();

// Configure JWT authentication for the API.
// The Identity cookie stays the default scheme for pages; API controllers request the
// JWT scheme explicitly, so a browser cookie can never authorize an API call.
builder.Services.AddAuthentication()
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "RoyaClinic",
        ValidAudience = builder.Configuration["Jwt:Audience"] ?? "RoyaClinicAPI",
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
    options.Events = new JwtBearerEvents { OnTokenValidated = DatabaseSignIn.ValidateToken };
});

// Configure authorization policies
builder.Services.AddAuthorization(options =>
{
    AuthorizationPolicies.ConfigurePolicies(options);
});

// Register custom services
builder.Services.AddScoped<PermissionService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<ReminderService>();
builder.Services.AddScoped<ExportService>();
builder.Services.AddScoped<ImportService>();
builder.Services.AddScoped<ApiAuthService>();
builder.Services.AddScoped<ClinicBranchService>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<BillingService>();
builder.Services.AddScoped<InsuranceService>();
builder.Services.AddScoped<VisitService>();
builder.Services.AddScoped<WorkflowService>();
builder.Services.AddScoped<MedicalHistoryService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<SearchService>();
builder.Services.AddScoped<FileStorageService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<MoneyService>();
builder.Services.AddScoped<PriceService>();
builder.Services.AddScoped<PatientRegistry>();
builder.Services.AddScoped<PatientAccountService>();
builder.Services.AddScoped<ReferralService>();
builder.Services.AddScoped<AccountEmails>();

// Payment and SMS companies. Add another one here, and the super admin can choose it.
builder.Services.AddHttpClient<GatewayClient>(client => client.Timeout = TimeSpan.FromSeconds(15))
    .RemoveAllLoggers(); // the addresses contain keys
builder.Services.AddScoped<IGateway, ZarinpalGateway>();
builder.Services.AddScoped<IGateway, ZibalGateway>();
builder.Services.AddScoped<IGateway, KavenegarGateway>();
builder.Services.AddScoped<IGateway, SmsIrGateway>();
builder.Services.AddScoped<GatewayService>();
builder.Services.AddScoped<SubscriptionService>();

// Anybody can sign up a clinic, so a program must not be able to do it all day.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("signup", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromHours(1) }));
    // Sending and guessing codes, for each account.
    options.AddPolicy("phonecode", http => RateLimitPartition.GetFixedWindowLimiter(
        http.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromHours(1) }));
});
builder.Services.AddScoped<DatabaseSetupService>();
builder.Services.AddScoped<RoyaClinic.Website.Services.IEmailService, RoyaClinic.Website.Services.EmailService>();
builder.Services.AddHttpContextAccessor();

// Register background services
builder.Services.AddHostedService<ReminderBackgroundService>();

// Configure cookie settings
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromHours(24);
    options.SlidingExpiration = true;
    options.Events.OnValidatePrincipal = DatabaseSignIn.ValidateCookie;
});

// nginx receives the https requests and passes them on as http. Without this, the site would
// build http addresses, for example for the return from a payment. Only for servers where
// nothing but that proxy can reach this port.
var behindProxy = builder.Configuration.GetValue("ReverseProxy:Enabled", false);
if (behindProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

var app = builder.Build();

// Stop here, with a clear message, if there is no database to use.
_ = app.Services.GetRequiredService<DatabaseConnectionStore>().Active;

if (args.Contains(PrepareDatabaseCommand.Name))
{
    return await PrepareDatabaseCommand.Run(app.Services);
}

if (behindProxy)
{
    app.UseForwardedHeaders();
}

// Configure the HTTP request pipeline.
// Add global exception handler middleware (should be early in pipeline)
app.UseGlobalExceptionHandler();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Enable session middleware
app.UseSession();

app.UseRouting();

// Enable Swagger in development
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Roya Clinic API v1");
        options.RoutePrefix = "api-docs";
    });
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// CSS, scripts and images must stay reachable from the login page.
app.MapStaticAssets().AllowAnonymous();

// For the deploy scripts and monitoring. It tells nothing about the clinic.
app.MapGet("/health", async (ClinicDataContext db) =>
    await db.Database.CanConnectAsync() ? Results.Text("ok") : Results.StatusCode(StatusCodes.Status503ServiceUnavailable)).AllowAnonymous();

// Map API controllers
app.MapControllers();

// Map MVC controllers
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
return 0;

// Lets the regression tests start the real application.
public partial class Program;
