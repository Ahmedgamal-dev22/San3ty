using Microsoft.EntityFrameworkCore;
using San3ty.Application.Interfaces;
using San3ty.Application.Mapping;
using San3ty.Infrastructure.Data;
using San3ty.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Database Configuration (SQL Server with Migrations)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (!string.IsNullOrEmpty(connectionString))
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

// Application Services
builder.Services.AddScoped<ITechnicianService, TechnicianService>();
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

        DbSeeder.Seed(context);
        logger.LogInformation("Database seeded with mock data successfully.");
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Could not connect to SQL Server or apply migrations. Falling back to EnsureCreated.");
        try
        {
            context.Database.EnsureCreated();
            DbSeeder.Seed(context);
        }
        catch (Exception innerEx)
        {
            logger.LogError(innerEx, "Failed to initialize database.");
        }
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Technician}/{action=Dashboard}/{id?}");

app.Run();
