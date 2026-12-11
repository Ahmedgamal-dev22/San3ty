using System.Globalization;
using FluentValidation;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using San3ty.Application.Interfaces;
using San3ty.Application.Interfaces.Admin;
using San3ty.Application.Interfaces.Customer;
using San3ty.Application.Interfaces.Notifications;
using San3ty.Application.Interfaces.Payments;
using San3ty.Application.Interfaces.Repositories;
using San3ty.Application.Interfaces.Storage;
using San3ty.Application.Interfaces.Technicians;
using San3ty.Application.Mapping;
using San3ty.Application.Validators.Technician;
using San3ty.Domain.Entities.Models;
using San3ty.Infrastructure.Data;
using San3ty.Infrastructure.Repositories;
using San3ty.Infrastructure.Services;
using San3ty.Web.Resources;

var builder = WebApplication.CreateBuilder(args);

// Localization Services
builder.Services.AddLocalization();

// Add services to the container.
builder.Services.AddControllersWithViews()
    .AddViewLocalization()
    .AddDataAnnotationsLocalization(options =>
    {
        options.DataAnnotationLocalizerProvider = (type, factory) =>
            factory.Create(typeof(SharedResource));
    });

// Database Configuration: Production requires SQL Server; InMemory fallback only in Development
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
var useSqlServer = false;

if (!builder.Environment.IsDevelopment())
{
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("Production database ConnectionStrings:DefaultConnection is missing.");
    }
    useSqlServer = true;
}
else if (!args.Contains("--inmemory") && !string.IsNullOrEmpty(connectionString))
{
    try
    {
        var testBuilder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString)
        {
            ConnectTimeout = 3,
            InitialCatalog = "master"
        };
        using var testConn = new Microsoft.Data.SqlClient.SqlConnection(testBuilder.ConnectionString);
        testConn.Open();
        useSqlServer = true;
    }
    catch
    {
        useSqlServer = false;
    }
}

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (useSqlServer)
    {
        options.UseSqlServer(connectionString, sql =>
            sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
    }
    else
    {
        options.UseInMemoryDatabase("San3tyDb");
    }
});

// Microsoft Identity Package Configuration (DEPI Technical Specification)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Password settings
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.Password.RequiredLength = 6;
    options.Password.RequiredUniqueChars = 0;

    // User settings
    options.User.RequireUniqueEmail = true;

    // Lockout protection against brute-force attacks
    options.Lockout.AllowedForNewUsers = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);

    // SignIn settings
    options.SignIn.RequireConfirmedAccount = false;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// Cookie Authentication Configuration (DEPI State Management & Cookies)
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.Name = "San3ty.AuthCookie";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.SlidingExpiration = true; // Auto refresh session on activity
});

// AutoMapper
builder.Services.AddAutoMapper(typeof(TechnicianMappingProfile).Assembly);

// FluentValidation (Validators registration)
builder.Services.AddValidatorsFromAssemblyContaining<CreateTechnicianValidator>();

// Repositories (Repository Pattern - PDF Chapter 3)
builder.Services.AddScoped<ITechnicianRepository, TechnicianRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();

// Application Services (Segregated Interfaces - ISP)
builder.Services.AddScoped<ITechnicianDashboardService, TechnicianService>();
builder.Services.AddScoped<IBookingService, TechnicianService>();
builder.Services.AddScoped<IBookingCostService, TechnicianService>();
builder.Services.AddScoped<ICalendarService, TechnicianService>();
builder.Services.AddScoped<IWalletService, TechnicianService>();
builder.Services.AddScoped<IReviewService, TechnicianService>();
builder.Services.AddScoped<ITechnicianProfileService, TechnicianService>();
builder.Services.AddScoped<ITechnicianRegistrationService, TechnicianService>();
builder.Services.AddScoped<ITechnicianMockService, TechnicianService>();

// Admin Services (Segregated Interfaces - ISP)
builder.Services.AddScoped<IAdminDashboardService, AdminService>();
builder.Services.AddScoped<IAdminTechnicianService, AdminService>();
builder.Services.AddScoped<IAdminComplaintService, AdminService>();
builder.Services.AddScoped<IAdminFinancialService, AdminService>();
builder.Services.AddScoped<IAdminUserService, AdminService>();
builder.Services.AddScoped<IAdminSettingsService, AdminService>();
builder.Services.AddScoped<IAdminOperationsService, AdminService>();

// Customer Services (Segregated Interfaces - ISP)
builder.Services.AddScoped<ICustomerCatalogService, CustomerService>();
builder.Services.AddScoped<ICustomerBookingService, CustomerService>();
builder.Services.AddScoped<ICustomerInvoiceService, CustomerService>();
builder.Services.AddScoped<ICustomerSupportService, CustomerService>();
builder.Services.AddScoped<ICustomerProfileService, CustomerService>();
builder.Services.AddScoped<ICustomerMockService, CustomerService>();

// External & Infrastructure Services (Phase 3 Integrations)
builder.Services.AddHttpClient<IStripePaymentService, StripePaymentService>();
builder.Services.AddHttpClient("GoogleOAuth", client => client.Timeout = TimeSpan.FromSeconds(15));
builder.Services.AddScoped<IEmailService, SmtpEmailService>();
builder.Services.AddScoped<IFileUploadService, LocalFileUploadService>();

builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Support Reverse Proxies (IIS / Nginx / Azure / Docker) for HTTPS & OAuth Redirect URIs
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

// Automatically Apply Migrations & Seed Database at Startup
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    var context = services.GetRequiredService<AppDbContext>();

    try
    {
        if (context.Database.IsRelational())
        {
            context.Database.Migrate();
            logger.LogInformation("SQL Server Database migrated successfully.");
        }
        else
        {
            context.Database.EnsureCreated();
        }

        await IdentitySeeder.EnsureIdentitySchemaAsync(context);
        DbSeeder.Seed(context, includeDemoData: app.Environment.IsDevelopment());
        await IdentitySeeder.SeedAsync(services, includeDemoData: app.Environment.IsDevelopment(), app.Configuration);
        logger.LogInformation("Database initialized and seeded successfully (IsDevelopment={IsDev}).", app.Environment.IsDevelopment());
    }
    catch (Exception ex)
    {
        if (!app.Environment.IsDevelopment())
        {
            logger.LogCritical(ex, "Production database migration or initialization failed.");
            throw;
        }

        logger.LogWarning(ex, "Could not connect to SQL Server or apply migrations in Development. Falling back to EnsureCreated.");
        try
        {
            context.Database.EnsureCreated();
            await IdentitySeeder.EnsureIdentitySchemaAsync(context);
            DbSeeder.Seed(context, includeDemoData: true);
            await IdentitySeeder.SeedAsync(services, includeDemoData: true, app.Configuration);
        }
        catch (Exception innerEx)
        {
            logger.LogError(innerEx, "Failed to initialize database.");
        }
    }
}

// Optional Command-line Test Execution for End-to-End Verification
if (args.Contains("--test-workflow"))
{
    await San3ty.Web.TestWorkflowRunner.RunAsync(app.Services);
    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Request Localization Middleware
var supportedCultures = new[]
{
    new CultureInfo("ar-EG"),
    new CultureInfo("ar"),
    new CultureInfo("en-US"),
    new CultureInfo("en")
};

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("ar-EG"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
};

// Ensure cookie provider is prioritized
localizationOptions.RequestCultureProviders.Insert(0, new CookieRequestCultureProvider());

app.UseRequestLocalization(localizationOptions);

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Customer}/{action=Index}/{id?}");

app.Run();
