using System.Globalization;
using FluentValidation;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using San3ty.Application.Interfaces;
using San3ty.Application.Interfaces.Admin;
using San3ty.Application.Interfaces.Customer;
using San3ty.Application.Interfaces.Repositories;
using San3ty.Application.Interfaces.Technicians;
using San3ty.Application.Mapping;
using San3ty.Application.Validators.Technician;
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

// Database Configuration (SQL Server with Migrations)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (!args.Contains("--inmemory") && !string.IsNullOrEmpty(connectionString))
    {
        options.UseSqlServer(connectionString, sql =>
            sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
    }
    else
    {
        options.UseInMemoryDatabase("San3tyMockDb");
    }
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

// Customer Services (Segregated Interfaces - ISP)
builder.Services.AddScoped<ICustomerCatalogService, CustomerService>();
builder.Services.AddScoped<ICustomerBookingService, CustomerService>();
builder.Services.AddScoped<ICustomerInvoiceService, CustomerService>();
builder.Services.AddScoped<ICustomerSupportService, CustomerService>();
builder.Services.AddScoped<ICustomerProfileService, CustomerService>();
builder.Services.AddScoped<ICustomerMockService, CustomerService>();

builder.Services.AddHttpContextAccessor();

var app = builder.Build();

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

        DbSeeder.Seed(context, includeDemoData: app.Environment.IsDevelopment());
        logger.LogInformation("Database seeded with mock data successfully.");
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Could not connect to SQL Server or apply migrations. Falling back to EnsureCreated.");
        try
        {
            context.Database.EnsureCreated();
            DbSeeder.Seed(context, includeDemoData: app.Environment.IsDevelopment());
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

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Technician}/{action=Dashboard}/{id?}");

app.Run();
