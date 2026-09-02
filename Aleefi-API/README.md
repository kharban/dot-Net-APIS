# Aleefi API (اليفي)

Backend for **Aleefi**, a pet-services marketplace for Saudi Arabia (a Rover/petsy.pl-style
two-sided marketplace connecting pet owners with pet sitters). ASP.NET Core 8 Web API, C#,
EF Core Code-First, bilingual (English/Arabic) throughout.

This lives at `Aleefi-API/` and is entirely independent of `Kharban-API-Core/` (a separate,
unrelated legacy product) — nothing under that directory was touched.

## Project layout

```
Aleefi-API/
  Aleefi.sln
  Aleefi.Api/
    Domain/            entities + enums (Customer, Provider, Pet, Booking, Payment, ...)
    Application/
      DTOs/             request/response records
      Services/         BookingService, PricingService, AvailabilityService, AuthService
      Interfaces/       ISmsSender, IPaymentGateway, IPushNotificationSender, IJwtTokenService
    Infrastructure/
      Data/              AleefiDbContext, DbSeeder
      Migrations/        EF Core Code-First migrations
      Services/          sandbox implementations of the interfaces above + JwtTokenService
    Controllers/
      App/               customer/provider-facing routes under /api/v1/...
      Admin/              back-office routes under /api/v1/admin/...
```

## Running locally

Requires the .NET 8 SDK.

```bash
cd Aleefi-API/Aleefi.Api
dotnet restore
dotnet ef database update      # creates aleefi.dev.db (SQLite) — needs `dotnet tool install --global dotnet-ef`
dotnet run
```

The app auto-applies migrations and seeds demo data on startup when `ASPNETCORE_ENVIRONMENT=Development`
(the default via `Properties/launchSettings.json`). Swagger UI is available at `http://localhost:<port>/swagger`
in Development only — it is never registered in Production.

### Demo accounts (seeded)

- **Admin**: `admin@aleefi.sa` / `Admin@12345` — `POST /api/v1/admin/auth/login`
- **Customers**: `+966501234567` (Sara, Riyadh), `+966502345678` (Faisal, Jeddah)
- **Providers**: `+966551112233` (Nora, Riyadh, Boarding/Day Care, approved), `+966552223344` (Khalid, Dammam, Walking/Drop-In, approved)

App users authenticate with phone + OTP (`POST /api/v1/auth/otp/request` then `/otp/verify`). In
Development the OTP response includes a `devCode` field so you can test without a real SMS
provider — that field is omitted outside Development.

## Configuration

| Setting | Where | Notes |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | appsettings | SQLite path in Development; SQL Server connection string in Production |
| `Jwt:Secret` | appsettings / env | **Placeholder only** in `appsettings.Development.json` for local dev. `appsettings.json` (used outside Development) ships this empty and the app **refuses to start** without a real value — set it via the `Jwt__Secret` environment variable or `dotnet user-secrets` before deploying anywhere real. Generate a strong random value (e.g. `openssl rand -base64 48`); never reuse the dev placeholder. |
| `Cors:AllowedOrigins` | appsettings | Explicit origin allow-list (no `AllowAnyOrigin`) — add your web/app client origins here. |

## External integrations (mocked for the sandbox)

No real external accounts are wired up; each interface has a working mock plus an XML-doc
comment pointing to where the real KSA integration goes:

- `ISmsSender` → `Infrastructure/Services/ConsoleSmsSender.cs` (logs OTP instead of sending SMS; production: Unifonic/Msegat/Taqnyat)
- `IPaymentGateway` → `Infrastructure/Services/MockPaymentGateway.cs` (always succeeds with a fake transaction id; production: Moyasar/HyperPay/Tap/PayTabs). The API never stores raw card data — only an opaque `payment_method_token`.
- `IPushNotificationSender` → `Infrastructure/Services/ConsolePushNotificationSender.cs` (logs instead of pushing; production: FCM/APNs)

## Booking lifecycle

`Requested → Accepted (pricing snapshot computed) → Confirmed (payment captured) → InProgress → Completed`,
with `Declined`/`Cancelled` as terminal off-ramps. Pricing = `rate × duration + extra-pet fee`,
platform commission (default 15%, admin-configurable) deducted for the sitter payout, and 15% Saudi
VAT (admin-configurable) applied to the customer-facing total — see `Application/Services/PricingService.cs`.

## Verification performed

- `dotnet build` — succeeds, 0 warnings/errors.
- `dotnet ef database update` — creates the SQLite dev DB; 22 tables generated from Code-First migrations; seed data loads (categories, CMS, FAQs, admin, 2 customers/2 providers/2 pets, one completed demo booking with payment/review/payout).
- `dotnet run` boots; Swagger UI at `/swagger` lists all 66 endpoints across App and Admin controllers.
- Smoke-tested via curl: OTP request/verify → JWT (customer, provider, admin), category list, full booking happy paths for both an overnight service (Boarding, with report-card) and a per-visit service (Dog Walking, with GPS check-in/check-out), payment capture, review + reply, admin dashboard KPIs/charts, CSV export, KYC-adjacent endpoints.
