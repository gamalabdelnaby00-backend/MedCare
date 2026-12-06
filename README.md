# MedCare

**MedCare** is a clinic-management and appointment-booking platform built with **.NET 10**, **Clean Architecture**, **ASP.NET Core**, **SQL Server**, and **Entity Framework Core**.

The solution separates domain logic, application use cases, infrastructure, and HTTP endpoints to keep the codebase organized and maintainable.

## Solution Structure

| Project | Responsibility |
|---|---|
| `MedCare.Domain` | Domain entities and enums. |
| `MedCare.Application` | Application use cases, DTOs, and interfaces. |
| `MedCare.Infrastructure` | Entity Framework Core, SQL Server repositories, and security infrastructure. |
| `MedCare.API` | HTTP API, authentication, and authorization. |
| `Tests` | xUnit unit and integration tests. |

## Key Features

- Clinic management and public appointment booking.
- Doctor specialty and branch assignments.
- Public booking endpoints that do not require a patient account.
- Appointment requests are created with `Pending` status for reception review.
- Booking request rate limiting: five requests per IP per minute.
- Payment workflows for cash, InstaPay, bank transfers, Visa, and Vodafone Cash.
- Paymob integration using the Intention API and signed transaction-processed webhooks.

## Configuration

Use **Visual Studio User Secrets** for local development configuration. Do not commit credentials or secret values to source control.

Configure the following settings for `MedCare.API`:

| Setting | Purpose |
|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server connection string. |
| `Jwt:Key` | JWT signing key (at least 32 UTF-8 bytes). |
| `Jwt:Issuer` | JWT issuer. |
| `Jwt:Audience` | JWT audience. |

Optional bootstrap administrator settings are read from the `BootstrapAdmin` configuration section. Keep any credentials in User Secrets or environment variables.

Paymob credentials must also be supplied through User Secrets or environment variables. Never commit real API keys, secrets, or credentials.

## Database Setup

In Visual Studio, set `MedCare.API` as the startup project and open **Tools → NuGet Package Manager → Package Manager Console**.

Apply the existing migrations:

```powershell
Update-Database -Project MedCare.Infrastructure -StartupProject MedCare.API
```

To create a migration after making and verifying a model change:

```powershell
Add-Migration MigrationName -Project MedCare.Infrastructure -StartupProject MedCare.API
```

Then apply it:

```powershell
Update-Database -Project MedCare.Infrastructure -StartupProject MedCare.API
```

## Build and Test

Run the following commands from the solution directory using the **.NET 10 SDK**:

```bash
dotnet restore MedCare.slnx
```

```bash
dotnet build MedCare.slnx
```

```bash
dotnet test Tests/Tests.csproj
```

## Public Booking API

The public booking API does not require a patient account:

| Method | Endpoint | Description |
|---|---|---|
| `GET` | `/api/public/clinic` | Retrieves public clinic information. |
| `GET` | `/api/public/availability` | Retrieves appointment availability. |
| `POST` | `/api/public/bookings` | Submits a booking request. |

New public booking requests are created with `Pending` status for reception review. The booking `POST` endpoint is rate-limited to five requests per IP per minute.

## Payments

- **Cash:** Settled at the clinic counter.
- **InstaPay and bank transfers:** Require manual confirmation.
- **Visa and Vodafone Cash:** Use the Paymob Intention API and signed transaction-processed webhooks.

Configure Paymob credentials using User Secrets or environment variables. Do not commit real keys.

## Doctor Specialty and Branch Assignments

Doctor creation and updates require one specialty and one or more branches. The selected specialty must be enabled and active in every assigned branch, and all assignments must belong to the same clinic.

## Verification Status

This delivery has not been built or executed in the authoring environment because the .NET SDK and SQL Server were unavailable.

Before treating the project as a production release, complete and verify:

- NuGet restore, build, and automated tests.
- SQL Server migration rehearsal.
- Paymob sandbox callback testing.

Do not consider the project production-ready until these checks have passed.
