# MedCare – Phase 3

## Delivered in this phase

- Added a branch-to-specialty association (`BranchSpecialties`).
- Added an API to list specialties enabled for a branch.
- Added an API to replace the enabled specialties for a branch.
- Validation ensures that selected specialties belong to the same clinic as the branch, and that the branch, department, and specialty are active.
- Added `Branches.Update` authorization to the configuration endpoint.
- Added repository/service registrations and two xUnit service tests.
- Added EF Core migration `20261121040000_AddBranchSpecialties` and updated the model snapshot.

## API

- `GET /api/branches/{branchId}/specialties` – public read for the clinic booking website.
- `PUT /api/branches/{branchId}/specialties` – requires `Branches.Update`.

Request body:

```json
{
  "specialtyIds": ["00000000-0000-0000-0000-000000000001"]
}
```

Sending an empty array removes all specialties enabled for that branch.

## Database migration

From Visual Studio Package Manager Console:

```powershell
Update-Database -Project MedCare.Infrastructure -StartupProject MedCare.API
```

The migration creates `BranchSpecialties` and its foreign keys and unique indexes.

## Verification status

The source changes and migration were reviewed statically. Build, migration execution, and xUnit tests were not run in this environment because the .NET SDK is unavailable here. Run Build and the complete Tests project in Visual Studio before treating this phase as verified.

## Next phase

- Enforce one specialty per doctor.
- Require a doctor's selected specialty to be enabled in each branch assigned to that doctor.
- Extend doctor create/update DTOs and endpoints with specialty assignment.
- Add tests for doctor-to-branch specialty consistency.
