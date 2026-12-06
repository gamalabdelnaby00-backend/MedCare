# MedCare

MedCare is a responsive clinic-management and appointment-booking platform built with .NET 10, Clean Architecture, SQL Server, and EF Core.

## Solution projects

- `MedCare.Domain` – domain entities and enums.
- `MedCare.Application` – use cases, DTOs, and interfaces.
- `MedCare.Infrastructure` – EF Core, SQL Server repositories, and security infrastructure.
- `MedCare.API` – HTTP API, authentication, and authorization.
- `Tests` – xUnit unit and integration tests.

## Configuration

Configure the following values using Visual Studio User Secrets for `MedCare.API`; do not commit credentials:

- `ConnectionStrings:DefaultConnection`
- `Jwt:Key` (at least 32 UTF-8 bytes)
- `Jwt:Issuer`
- `Jwt:Audience`

Optional bootstrap administrator settings are read from `BootstrapAdmin` configuration. Keep credentials in User Secrets or environment variables.

## Database

In Visual Studio Package Manager Console, select `MedCare.API` as the startup project and run:

```powershell
Update-Database -Project MedCare.Infrastructure -StartupProject MedCare.API
```

To create a new migration after a verified model change:

```powershell
Add-Migration MigrationName -Project MedCare.Infrastructure -StartupProject MedCare.API
Update-Database -Project MedCare.Infrastructure -StartupProject MedCare.API
```

## Build and test

Run from Visual Studio or a .NET 10 SDK terminal:

```powershell
dotnet restore MedCare.slnx
dotnet build MedCare.slnx
dotnet test Tests/Tests.csproj
```

## Public booking

The public booking API is account-less:

- `GET /api/public/clinic`
- `GET /api/public/availability`
- `POST /api/public/bookings`

Bookings are created as `Pending` for reception review. The booking POST is rate-limited to five requests per IP per minute.

## Product requirements and roadmap

See:

- `docs/MedCare-Requirements.md`
- `docs/MedCare-Implementation-Roadmap.md`
- `docs/design-reference/original/` for the supplied screen references.

## Verification note

This delivery has not been built or executed in this authoring environment because the .NET SDK and SQL Server are unavailable. Do not consider it a production release until restore/build/tests, SQL migration rehearsal, and Paymob sandbox callbacks have passed.

## Payments

Cash is settled at the clinic counter. InstaPay and bank transfers require manual confirmation. Visa and Vodafone Cash use the Paymob Intention API and signed transaction-processed webhooks. Configure all Paymob credentials in User Secrets or environment variables; do not commit real keys. See `docs/FINAL-REPAIR-REPORT.md` for endpoint details, refund limitations, and sandbox setup.

## Phase 4 – Doctor specialty and branch assignments

Doctor creation and update now require one specialty and one or more branches. The specialty must be enabled and active in every assigned branch, and all assignments must belong to the same clinic. See `docs/PHASE4_NOTES.md` for API details and migration instructions.
