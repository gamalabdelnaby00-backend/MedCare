# MedCare - Doctor Specialty & Branch Specialty Update

## Included changes
- A doctor now has one `DoctorSpecialty` relationship (one-to-one by `DoctorId`).
- A doctor can still be linked to multiple branches through `DoctorBranch`.
- Added `BranchSpecialty` as a many-to-many mapping between branches and specialties.
- Doctor creation now requires a valid active `SpecialtyId` and returns the selected specialty in its DTO.
- Added focused unit tests for missing specialty and creating a doctor with one specialty across multiple branches.
- Updated the EF Core model snapshot and migration target model.

## Migration safety
Migration: `20261121070000_EnforceDoctorSpecialtyAndAddBranchSpecialties`

The migration intentionally does **not** delete duplicate doctor-specialty rows. If an existing doctor has more than one specialty, the migration stops with a clear SQL error. Resolve those records deliberately, then rerun `Update-Database`.

Before applying any migration to a database containing important data, create a SQL Server backup.

## Build/test verification
This package was statically reviewed, but `dotnet build` and `dotnet test` were not run because the current work environment does not have the .NET SDK installed. Run both from Visual Studio after extracting the package.
