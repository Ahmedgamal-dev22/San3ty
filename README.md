# San3ty (صنعتي)

San3ty is an on-demand home maintenance platform for the Egyptian market. It connects customers with
verified technicians (plumbing, electrical, air conditioning, home appliances, carpentry) and runs the
whole job as a governed process: booking, online deposit, technician response, execution, invoice,
payment, warranty, review and dispute.

The project was built as the graduation project of the **DEPI .NET Full Stack Track**
(Digital Egypt Pioneers Initiative, 2026).

---

## Table of contents

- [What the platform does](#what-the-platform-does)
- [Tech stack](#tech-stack)
- [Architecture](#architecture)
- [Repository structure](#repository-structure)
- [Prerequisites](#prerequisites)
- [Configuration](#configuration)
- [Running the project](#running-the-project)
- [Seeded accounts](#seeded-accounts)
- [Payments with Stripe](#payments-with-stripe)
- [Routing and endpoints](#routing-and-endpoints)
- [Database](#database)
- [Tests](#tests)
- [Documentation](#documentation)
- [Team](#team)

---

## What the platform does

The system has three roles, and each one has its own portal.

**Customer (`Client`)**
- Browse the service catalog and search technicians by specialty, governorate, district, inspection fee,
  rating, availability today, with paging and sorting.
- Book a technician for a date and a time slot, then pay the inspection deposit online before the request
  is sent to the technician.
- Track the booking, accept a proposed reschedule, cancel inside the cancellation policy, approve or reject
  an extra-cost request raised by the technician, and pay the remaining invoice balance.
- Rate the completed job, request a warranty visit on a specific invoice line, file a complaint, and keep a
  saved address book.
- Use the diagnosis assistant, which suggests a specialty and an expected price range from a written
  description of the problem.

**Technician (`Provider`)**
- Register with a personal photo and verification documents, and wait for admin verification.
- Receive incoming booking requests, accept, reject or propose another time, then start the service.
- Raise an extra-cost request, issue the invoice, and manage availability slots on a calendar.
- Track the wallet balance, request a withdrawal, review service areas, and read customer reviews.

**Admin**
- Verify technicians and review their documents.
- Handle complaints, withdrawal requests, warranty claims, bookings and reviews.
- Manage user accounts and their status, the service catalog, inspection fees and the commission rate.
- Follow the financial transactions ledger and the platform dashboard.

---

## Tech stack

| Area | What is used |
| --- | --- |
| Runtime / framework | .NET 8, ASP.NET Core MVC (Razor views, server-rendered, no SPA) |
| Language | C# 12, nullable reference types enabled |
| Data access | EF Core 8 with SQL Server, code-first migrations (InMemory provider available for local runs) |
| Identity | ASP.NET Core Identity with roles `Admin`, `Provider`, `Client`, cookie authentication, account lockout, e-mail OTP for two-factor sign-in, Google OAuth |
| Validation | FluentValidation 11, plus data annotations on view models |
| Mapping | AutoMapper 13 |
| Payments | Stripe Checkout (EGP), plus a signed webhook endpoint |
| E-mail | SMTP (`SmtpEmailService`) for OTP, password reset and booking notifications |
| Files | Local file upload service for personal photos and technician documents |
| Localization | ar-EG (default) and en-US, `.resx` resources, culture cookie |
| Tests | xUnit, coverlet |

---

## Architecture

Clean Architecture, four projects, dependencies pointing inward only:

```
San3ty.Web  ──►  San3ty.Infrastructure  ──►  San3ty.Application  ──►  San3ty.Domain
      └──────────────────────────────────────────────────────────────────┘
```

- **San3ty.Domain** – entities (TPH `User` hierarchy: `Customer`, `Technician`, `Admin`), enums, and pure
  domain services such as `CancellationPolicy`.
- **San3ty.Application** – service interfaces split per use case (interface segregation), view models,
  FluentValidation validators and AutoMapper profiles. No EF Core queries here beyond the abstractions.
- **San3ty.Infrastructure** – `AppDbContext`, entity configurations, migrations, repositories, and the
  concrete services: `CustomerService`, `TechnicianService`, `AdminService`, `StripePaymentService`,
  `SmtpEmailService`, `LocalFileUploadService`, plus `IdentitySeeder` and `DbSeeder`.
- **San3ty.Web** – MVC controllers, Razor views, `wwwroot` assets, `Program.cs` (DI, Identity, localization,
  middleware pipeline, startup migration and seeding).

Patterns used in the code: repository, service-per-interface, state-machine style booking transitions,
optimistic concurrency on wallets, and soft locking of time slots while a customer is paying.

---

## Repository structure

```
San3ty.slnx
├── src/
│   ├── San3ty.Domain/            entities, enums, domain services
│   ├── San3ty.Application/       interfaces, view models, validators, mapping
│   ├── San3ty.Infrastructure/    DbContext, configurations, migrations, repositories, services
│   └── San3ty.Web/               controllers, views, wwwroot, Program.cs, appsettings
├── tests/
│   └── San3ty.Application.UnitTests/
├── docs/                         SRS, class specs, state notes (source markdown)
├── documentation/                PDFs: SRS, business documentation, features, API endpoints, ERD, presentation
├── nuget.config
└── package.json                  only for the documentation tooling (pptx/pdf generation)
```

---

## Prerequisites

- **.NET 8 SDK** (8.0 or later)
- **SQL Server** 2019 or later, or SQL Server LocalDB, or any reachable SQL Server instance
- Optional: `dotnet-ef` CLI (`dotnet tool install --global dotnet-ef --version 8.*`) if you want to run
  migrations by hand
- Optional: a Stripe account with test keys, and an SMTP mailbox, for the payment and e-mail flows

Node.js is **not** required to build or run the application. `package.json` only exists for the scripts that
generate the documentation PDFs and the presentation.

---

## Configuration

> **The values committed in `src/San3ty.Web/appsettings.json` are placeholders.**
> The connection string ships with `Password=NEW_PASSWORD`, and the Stripe, SMTP and Google keys are empty
> strings. The application will not connect to a database, send e-mail, or open a Stripe checkout until you
> replace them.

`src/San3ty.Web/appsettings.json`:

| Key | Meaning |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | SQL Server connection string |
| `Stripe:PublishableKey`, `Stripe:SecretKey` | Stripe API keys used to open a Checkout session |
| `Stripe:WebhookSecret` | Signing secret of the webhook endpoint (`whsec_...`) |
| `Email:SmtpHost`, `SmtpPort`, `SmtpUser`, `SmtpPassword`, `FromEmail`, `FromName`, `EnableSsl` | SMTP mailbox used for OTP, password reset and notifications |
| `Authentication:Google:ClientId`, `ClientSecret` | Google OAuth credentials |
| `Seed:AdminEmail`, `Seed:AdminPassword` | Optional. In Production only, the seeder creates this admin account. Demo accounts are never seeded outside Development |

Keep real secrets out of the repository. For local development use user secrets, which the Web project is
already set up for (`UserSecretsId` is present in `San3ty.Web.csproj`):

```bash
dotnet user-secrets --project src/San3ty.Web set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=San3ty;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets --project src/San3ty.Web set "Stripe:SecretKey" "sk_test_..."
dotnet user-secrets --project src/San3ty.Web set "Stripe:WebhookSecret" "whsec_..."
```

---

## Running the project

### 1. Restore and build

```bash
dotnet restore
dotnet build
```

### 2. Prepare the database

Migrations are applied automatically when the application starts (`Program.cs` calls
`context.Database.Migrate()`), so step 2 is optional. To apply them by hand:

```bash
dotnet ef database update --project src/San3ty.Infrastructure --startup-project src/San3ty.Web
```

The migrations live in `src/San3ty.Infrastructure/Data/Migrations`:

- `20261019215710_InitialSan3tyDb` – full schema
- `20261211044636_SyncModel` – model sync (booking and payment location columns)

### 3. Run

```bash
dotnet run --project src/San3ty.Web
```

The app starts on **https://localhost:53283** (HTTP: `http://localhost:53285`). The default route opens the
customer catalog.

**Quick start without SQL Server.** If the configured SQL Server is unreachable, a Development run falls back
to an in-memory database automatically. You can also force it:

```bash
dotnet run --project src/San3ty.Web -- --inmemory
```

In that mode the schema is created with `EnsureCreated()` and the demo data is seeded, so the whole flow can be
walked through without a database server. Data is lost when the process stops.

### 4. Optional: run the built-in end-to-end workflow check

```bash
dotnet run --project src/San3ty.Web -- --test-workflow
```

This runs `TestWorkflowRunner` against the seeded data and prints the result, then exits without starting the
web server.

---

## Seeded accounts

Roles (`Admin`, `Provider`, `Client`) are seeded on every start. Demo accounts are seeded **only in
Development**:

| Role | E-mail | Password |
| --- | --- | --- |
| Admin | `admin@san3ty.eg` | `Admin@123456` |
| Provider (technician) | `tech@san3ty.eg` | `Tech@123456` |
| Client (customer) | `client@san3ty.eg` | `Client@123456` |

In Production, no demo account is created. Only roles are seeded, plus the admin defined by
`Seed:AdminEmail` and `Seed:AdminPassword` when both are set.

---

## Payments with Stripe

- The deposit is charged through **Stripe Checkout** in EGP. The session carries `BookingId`, `CustomerId`,
  `OrderNumber` and `PaymentType` in its metadata, and returns to `CheckoutSuccess` with the session id.
- The application never trusts the browser redirect. `CheckoutSuccess` and the webhook both re-read the
  session from the Stripe API before the booking is marked as paid.
- The webhook is `POST /api/payments/stripe-webhook`. It verifies the `Stripe-Signature` header
  (HMAC-SHA256 over `{timestamp}.{payload}`, 5-minute tolerance), and handles
  `checkout.session.completed`.
- To test locally:

  ```bash
  stripe listen --forward-to https://localhost:53283/api/payments/stripe-webhook
  ```

  then put the printed `whsec_...` into `Stripe:WebhookSecret`.
- Without a real `Stripe:SecretKey`, opening a checkout session fails with a clear message
  ("بوابة الدفع Stripe غير مهيأة حالياً"). A real key is required for the online deposit step.

Full endpoint reference: `documentation/San3ty_API_Endpoints_Documentation.pdf`.

---

## Routing and endpoints

MVC conventional routing with one default pattern:

```
{controller=Customer}/{action=Index}/{id?}
```

So `/Technician/Dashboard`, `/Admin/Bookings`, `/Customer/BookingDetails/12` are the real URLs. The only
attribute-routed API controller is the Stripe webhook (`api/payments/stripe-webhook`). Roles are enforced with
`[Authorize(Roles = ...)]` on the Admin and Technician controllers and per action on the Customer controller;
state-changing actions carry `[ValidateAntiForgeryToken]`.

All 101 endpoints, grouped by controller with method, route, description and required role, are documented in
`documentation/San3ty_API_Endpoints_Documentation.pdf`.

---

## Database

- 22 domain tables plus the ASP.NET Identity tables (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, ...).
- Users are stored with a TPH hierarchy in `Users` (`Discriminator` = `Customer` / `Technician` / `Admin`),
  and `AspNetUsers` carries the login and the optional `CustomerId` / `TechnicianId` link.
- Domain tables: `Services`, `ServiceAreas`, `AvailabilitySlots`, `Bookings`, `BookingMedia`,
  `ExtraCostRequests`, `Invoices`, `InvoiceItems`, `Payments`, `Refunds`, `Wallets`,
  `FinancialTransactions`, `WithdrawalRequests`, `CommissionSettings`, `Reviews`, `WarrantyRequests`,
  `Complaints`, `Violations`, `Notifications`, `TechnicianDocuments`, `OtpVerifications`, `Users`.
- Relationship diagram: `documentation/San3ty_ERD.pdf` (and `San3ty_ERD.png`).
- Delete behaviour is deliberate: `Restrict` on financial and booking relations, `Cascade` on owned children
  (invoice items, booking media, refunds).

---

## Tests

```bash
dotnet test
```

`tests/San3ty.Application.UnitTests` covers mapping profiles, FluentValidation rules, credit-card validation,
geolocation validation, document upload rules, Stripe checkout security and one end-to-end workflow test.

---

## Documentation

| File | Contents |
| --- | --- |
| `documentation/SRS_San3ty_v2.4_Final.docx` | Software requirements specification (Arabic) |
| `documentation/San3ty_Complete_Business_Documentation.pdf` | Business documentation: idea, problem, solution, features, governance |
| `documentation/FEATURES.pdf` | Feature-by-feature reference generated from the source code |
| `documentation/San3ty_API_Endpoints_Documentation.pdf` | All routes, grouped by controller, plus the Stripe webhook |
| `documentation/San3ty_ERD.pdf` | Entity relationship diagram and table dictionary |
| `documentation/San3ty_Business_Presentation.pptx` | Final presentation (12 slides) |

---

## Team

DEPI .NET Full Stack Track, 2026 — supervised by Eng. Abdelrahman Shaaban.

- Ahmed Gamal
- Shahd El-Shazly
- Arwa Mahmoud
- Mariam Ayman
- Mahmoud Abdelkader
- Salma Mahmoud
