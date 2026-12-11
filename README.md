# SafeGuard - Industrial Worker Safety Compliance & Incident Investigation Platform

ASP.NET Core 8 MVC + Web API + Entity Framework Core (Code First) + SQL Server. Course: INT402 Modern Web Programming Tools and Techniques.

## The 8 modules
| # | Module | Menu / URL |
|---|---|---|
| 1 | Admin Dashboard - employees, incidents, pending investigations, compliance %, monthly chart | `/` |
| 2 | Employee Management - add/update/delete, ID, department, designation, work location, training records | Employees |
| 3 | Safety Compliance Monitoring - PPE checks (helmet, gloves, shoes, jacket), area inspections, Pass/Fail, violators | Compliance |
| 4 | Incident Reporting - date/time, location, description, evidence upload, severity Low/Medium/High/Critical | Incidents |
| 5 | Incident Investigation - assign officer, root cause, witness statements, evidence, responsibility, PDF report | Investigations |
| 6 | CAPA - tasks, responsible employee, deadline, pending/completed, verification | CAPA |
| 7 | Safety Training - schedule, attendance, completion, certification expiry tracker | Training |
| 8 | Reports & Analytics - monthly incidents, department compliance, trends, violations, PDF export | Reports |

Plus a REST Web API (`/api/incidents`) tested with Postman.

## Run in Visual Studio 2022
1. Needed: Visual Studio 2022 with the **ASP.NET and web development** workload (installs .NET 8 SDK) and **SQL Server Express LocalDB** (Individual components > "SQL Server Express 2019 LocalDB").
   Use Visual Studio Installer > Modify if missing.
2. Unzip, then open `SafetyPlatform.sln` (File > Open > Project/Solution).
3. Wait for NuGet restore (needs internet). If not automatic: right-click Solution > Restore NuGet Packages.
4. Press **F5** (or the green `SafetyPlatform` button). The browser opens at https://localhost:5001. Accept the HTTPS dev certificate prompt.
5. The database `SafetyPlatformDb` is created and filled with demo data automatically.
   View it in View > SQL Server Object Explorer > (localdb)\MSSQLLocalDB > Databases.
6. Log in with a demo account below.

If you ran an older version earlier, delete the old database first (SQL Server Object Explorer > right-click SafetyPlatformDb > Delete) so the new tables are created.

### Not using LocalDB?
Edit `appsettings.json` > ConnectionStrings, e.g. `Server=.\\SQLEXPRESS;Database=SafetyPlatformDb;Trusted_Connection=True;TrustServerCertificate=True`.

### Demo logins
| Role | Email | Password |
|---|---|---|
| Admin | admin@safety.com | Admin@123 |
| Safety Officer | officer@safety.com | Officer@123 |
| Safety Officer | officer2@safety.com | Officer@123 |
| Employee | employee@safety.com | Employee@123 |

Employees can report incidents and view incidents/PPE/inspections; Admin and Safety Officers manage everything; only Admin can delete.

## Web API (Postman)
Import `Postman/SafeGuard.postman_collection.json`.
- GET `/api/incidents`, `/api/incidents/{id}`, `/api/incidents/severity/{Low|Medium|High|Critical}` - open
- POST, PUT `/api/incidents/{id}`, DELETE - need header `X-Api-Key: safety-api-key-123`

## SQL scripts (run after first launch, in SSMS or VS SQL Server Object Explorer)
- `Database/01_sql_commands_demo.sql` - DDL, constraints, DML, clauses, joins
- `Database/02_views_and_stored_procedures.sql` - views and stored procedures

## Notes
- Evidence files are saved in `App_Data/uploads` (JPG/PNG/PDF, max 5 MB) and are served only to logged-in users.
- PDF export uses QuestPDF (Community licence).
- Bootstrap, jQuery and Chart.js load from CDNs - internet is needed in the browser.
- Passwords are hashed with PBKDF2; cookie authentication with roles; antiforgery tokens on all forms.

## Syllabus mapping
| Unit | Where |
|---|---|
| I - .NET Core, CLI | `Program.cs`, `.csproj`, `dotnet run/build` |
| II - C# & OOP | `Models/`, `Services/` (interfaces, classes), exception handling in controllers |
| III - MVC | `Controllers/`, `Views/` (Razor, layout, sections, ViewStart), ViewBag/ViewData, TempData, Session, QueryString filters, model binding, validation |
| IV - Middleware, DI, Security | `Middleware/RequestTimingMiddleware.cs`, DI in `Program.cs`, EF Core Code First, cookie auth + roles |
| V - SQL Server | `Database/*.sql` |
| VI - Web API | `Controllers/Api/IncidentsApiController.cs`, Postman collection |
