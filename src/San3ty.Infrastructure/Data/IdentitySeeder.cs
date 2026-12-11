using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using San3ty.Domain.Entities.Models;

namespace San3ty.Infrastructure.Data;

/// <summary>
/// Seeds essential Identity Roles (Admin, Provider, Client) and default test accounts,
/// fulfilling Phase 1: Role Seeding & Identity Authentication specifications.
/// Also ensures Identity schema (AspNetUsers, AspNetRoles, etc.) exists in SQL Server.
/// </summary>
public static class IdentitySeeder
{
    public const string RoleAdmin = "Admin";
    public const string RoleProvider = "Provider";
    public const string RoleClient = "Client";

    public static async Task EnsureIdentitySchemaAsync(AppDbContext context)
    {
        if (!context.Database.IsRelational()) return;

        var sql = @"
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetRoles')
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUsers')
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        [FullName] nvarchar(max) NOT NULL DEFAULT N'',
        [Address] nvarchar(max) NOT NULL DEFAULT N'',
        [UserType] nvarchar(max) NOT NULL DEFAULT N'',
        [CustomerId] int NULL,
        [TechnicianId] int NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetRoleClaims')
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUserClaims')
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUserLogins')
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUserRoles')
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END

IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AspNetUserTokens')
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[Bookings]') AND name = 'Latitude')
BEGIN
    ALTER TABLE [Bookings] ADD [Latitude] float NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[Bookings]') AND name = 'Longitude')
BEGIN
    ALTER TABLE [Bookings] ADD [Longitude] float NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[Payments]') AND name = 'ClientLatitude')
BEGIN
    ALTER TABLE [Payments] ADD [ClientLatitude] float NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[Payments]') AND name = 'ClientLongitude')
BEGIN
    ALTER TABLE [Payments] ADD [ClientLongitude] float NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[Payments]') AND name = 'LocationAccuracy')
BEGIN
    ALTER TABLE [Payments] ADD [LocationAccuracy] float NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[Payments]') AND name = 'LocationTimestamp')
BEGIN
    ALTER TABLE [Payments] ADD [LocationTimestamp] datetime2 NULL;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[Payments]') AND name = 'IsLocationVerified')
BEGIN
    ALTER TABLE [Payments] ADD [IsLocationVerified] bit NOT NULL DEFAULT 0;
END

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID(N'[Payments]') AND name = 'DistanceFromServiceKm')
BEGIN
    ALTER TABLE [Payments] ADD [DistanceFromServiceKm] float NULL;
END
";
        await context.Database.ExecuteSqlRawAsync(sql);
    }

    public static async Task SeedAsync(IServiceProvider serviceProvider, bool includeDemoData = false, IConfiguration? configuration = null)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var context = serviceProvider.GetRequiredService<AppDbContext>();

        // 0. Ensure Identity Schema & Tables Exist
        await EnsureIdentitySchemaAsync(context);

        // 1. Seed Roles explicitly into AspNetRoles
        string[] roles = [RoleAdmin, RoleProvider, RoleClient];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Seed Initial Admin (From explicit configuration in Production, or demo defaults in Development)
        var configuredAdminEmail = configuration?["Seed:AdminEmail"];
        var configuredAdminPassword = configuration?["Seed:AdminPassword"];

        if (!includeDemoData)
        {
            if (!string.IsNullOrWhiteSpace(configuredAdminEmail) && !string.IsNullOrWhiteSpace(configuredAdminPassword))
            {
                var existingProdAdmin = await userManager.FindByEmailAsync(configuredAdminEmail);
                if (existingProdAdmin == null)
                {
                    var prodAdmin = new ApplicationUser
                    {
                        UserName = configuredAdminEmail,
                        Email = configuredAdminEmail,
                        FullName = "مدير المنصة",
                        UserType = RoleAdmin,
                        EmailConfirmed = true,
                        PhoneNumber = configuration?["Seed:AdminPhone"] ?? "01000000000",
                        Address = "الإدارة العامة"
                    };

                    var result = await userManager.CreateAsync(prodAdmin, configuredAdminPassword);
                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(prodAdmin, RoleAdmin);
                    }
                }
            }

            // Never seed hardcoded demo accounts/passwords outside Development
            return;
        }

        var adminEmail = !string.IsNullOrWhiteSpace(configuredAdminEmail) ? configuredAdminEmail : "admin@san3ty.eg";
        var adminPassword = !string.IsNullOrWhiteSpace(configuredAdminPassword) ? configuredAdminPassword : "Admin@123456";
        var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
        if (existingAdmin == null)
        {
            var adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "مدير المنصة العام",
                UserType = RoleAdmin,
                EmailConfirmed = true,
                PhoneNumber = "01000000000",
                Address = "القاهرة - المقر الرئيسي"
            };

            var result = await userManager.CreateAsync(adminUser, adminPassword);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, RoleAdmin);
            }
        }

        // 3. Seed Default Technician (Provider)
        var techEmail = "tech@san3ty.eg";
        var existingTech = await userManager.FindByEmailAsync(techEmail);
        if (existingTech == null)
        {
            var firstTech = context.Technicians.FirstOrDefault();
            var techUser = new ApplicationUser
            {
                UserName = techEmail,
                Email = techEmail,
                FullName = firstTech?.FullName ?? "الأسطى أحمد إبراهيم (سباك)",
                UserType = RoleProvider,
                EmailConfirmed = true,
                PhoneNumber = firstTech?.PhoneNumber ?? "01099887766",
                Address = "الجيزة - شارع فيصل",
                TechnicianId = firstTech?.Id
            };

            var result = await userManager.CreateAsync(techUser, "Tech@123456");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(techUser, RoleProvider);
            }
        }

        // Also ensure all database technicians have Identity login accounts
        var allTechs = await context.Technicians.ToListAsync();
        foreach (var t in allTechs)
        {
            if (!string.IsNullOrEmpty(t.Email) && await userManager.FindByEmailAsync(t.Email) == null)
            {
                var user = new ApplicationUser
                {
                    UserName = t.Email,
                    Email = t.Email,
                    FullName = t.FullName,
                    UserType = RoleProvider,
                    EmailConfirmed = true,
                    PhoneNumber = t.PhoneNumber,
                    Address = "القاهرة / الجيزة",
                    TechnicianId = t.Id
                };
                var res = await userManager.CreateAsync(user, "Tech@123456");
                if (res.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, RoleProvider);
                }
            }
        }

        // 4. Seed Default Customer (Client)
        var clientEmail = "client@san3ty.eg";
        var existingClient = await userManager.FindByEmailAsync(clientEmail);
        if (existingClient == null)
        {
            var firstCustomer = context.Customers.FirstOrDefault();
            var clientUser = new ApplicationUser
            {
                UserName = clientEmail,
                Email = clientEmail,
                FullName = firstCustomer?.FullName ?? "م/ كريم عبد العزيز (عميل)",
                UserType = RoleClient,
                EmailConfirmed = true,
                PhoneNumber = firstCustomer?.PhoneNumber ?? "01012345678",
                Address = "القاهرة - مدينة نصر",
                CustomerId = firstCustomer?.Id
            };

            var result = await userManager.CreateAsync(clientUser, "Client@123456");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(clientUser, RoleClient);
            }
        }

        // Also ensure all database customers have Identity login accounts
        var allCusts = await context.Customers.ToListAsync();
        foreach (var c in allCusts)
        {
            if (!string.IsNullOrEmpty(c.Email) && await userManager.FindByEmailAsync(c.Email) == null)
            {
                var user = new ApplicationUser
                {
                    UserName = c.Email,
                    Email = c.Email,
                    FullName = c.FullName,
                    UserType = RoleClient,
                    EmailConfirmed = true,
                    PhoneNumber = c.PhoneNumber,
                    Address = $"{c.Governorate} - {c.District}",
                    CustomerId = c.Id
                };
                var res = await userManager.CreateAsync(user, "Client@123456");
                if (res.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, RoleClient);
                }
            }
        }
    }
}
