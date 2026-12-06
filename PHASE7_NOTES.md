# MedCare - Phase 7: Medical Records & Visits

## Included
- Medical-record read endpoint by patient.
- Update/create the patient's single shared medical record (blood type, allergies, chronic diseases, medical history, family history).
- Create a medical visit only against an active appointment belonging to the patient and currently checked in.
- Doctor and patient ownership are taken from the appointment/server-side data, not trusted from the request body.
- Prevent a second visit for the same appointment (also protected by the existing unique database index on MedicalVisits.AppointmentId).
- Capture chief complaint, symptoms, examination notes, treatment plan, follow-up notes, diagnoses, and vital signs.
- Basic range validation for vital-sign values.
- Retrieve a visit with diagnoses, vital signs, prescriptions, attachments, and lab orders/results loaded by the repository.
- Add `MedicalRecords.View`, `MedicalRecords.Manage`, and `MedicalVisits.Create` permission use; the new permission is added to AdminAccountInitializer.
- Add xUnit tests for successful visit creation, appointment state and ownership checks, duplicate visit prevention, invalid vital signs, and medical-record creation/update.

## Database
No migration was added in this phase. The MedicalRecords, MedicalVisits, Diagnoses, and VitalSigns tables and the unique MedicalVisits.AppointmentId index already exist in the current InitialCreate migration and model snapshot.

## Verification
The current execution environment does not have the .NET SDK, so this package was statically reviewed but `dotnet build` and `dotnet test` were not run here. Run `dotnet test` locally after extracting the package.
