# MedCare Phase 10.3 – Automatic Audit Logging

This is an additive patch. Do not replace existing project files.

## Files
- `MedCare.API/Middleware/AuditLogMiddleware.cs`: records successful state-changing API requests.
- `Tests/AuditLogs/AuditLogMiddlewarePolicyTests.cs`: tests the audit inclusion policy.

## Integration
1. Copy the files into the matching folders in your solution.
2. In `MedCare.API/Program.cs`, add this using:
   `using MedCare.API.Middleware;`
3. Register the middleware **after authentication and authorization**, and before mapping controllers:
   `app.UseMiddleware<AuditLogMiddleware>();`
   Keep it after `app.UseAuthentication();` and `app.UseAuthorization();` so user claims are available.
4. Ensure the API project already references `MedCare.Infrastructure` (it should, because it configures `MedCareDbContext`).
5. Ensure the `Tests` project references `MedCare.API` and `Microsoft.AspNetCore.App` (the existing integration tests generally require the API reference). If the API reference is missing, add a project reference rather than copying API code into another layer.

## Behavior and safety
- Logs successful POST/PUT/PATCH/DELETE requests only; GET/HEAD/OPTIONS/TRACE and failed responses (400+) are excluded.
- Does not record request bodies, passwords, tokens, payment card data, or other payload contents.
- Captures authenticated user ID when a GUID claim is available, controller/action, route GUID when available, status, timestamp, and remote IP.
- Audit-log endpoints are excluded to avoid recursive records.
- A logging failure is written to the application logger and does not change an already-produced API response.

## Verify
Run:
```powershell
dotnet build
dotnet test
```

No migration is included: this uses the existing `AuditLogs` table. This middleware logs successful HTTP mutations; background jobs and direct service calls outside HTTP requests still need explicit audit-writer calls if they must be audited.
