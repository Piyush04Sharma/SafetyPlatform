using SafetyPlatform.Models;
using SafetyPlatform.Services;

namespace SafetyPlatform.Data;

public static class DbSeeder
{
    public static void Seed(AppDbContext db, IPasswordService pw)
    {
        if (db.Users.Any()) return;

        User MakeUser(string name, string email, string password, string role)
        {
            var hash = pw.Hash(password, out var salt);
            return new User { FullName = name, Email = email, PasswordHash = hash, PasswordSalt = salt, Role = role };
        }

        var admin = MakeUser("System Admin", "admin@safety.com", "Admin@123", Roles.Admin);
        var officer = MakeUser("Priya Sharma", "officer@safety.com", "Officer@123", Roles.SafetyOfficer);
        var officer2 = MakeUser("Rakesh Mehta", "officer2@safety.com", "Officer@123", Roles.SafetyOfficer);
        var employee = MakeUser("Ravi Kumar", "employee@safety.com", "Employee@123", Roles.Employee);
        db.Users.AddRange(admin, officer, officer2, employee);

        var fab = new Department { Name = "Fabrication", Location = "Shop Floor A" };
        var chem = new Department { Name = "Chemical Processing", Location = "Plant B" };
        var ware = new Department { Name = "Warehouse & Logistics", Location = "Block C" };
        var maint = new Department { Name = "Maintenance", Location = "Workshop D" };
        db.Departments.AddRange(fab, chem, ware, maint);

        Worker W(string code, string name, string desig, Department d, string loc, int yearsAgo, bool cert, DateTime? expiry) => new()
        {
            EmployeeCode = code, FullName = name, Designation = desig, Department = d, WorkLocation = loc,
            JoinDate = DateTime.Today.AddYears(-yearsAgo), TrainingCertified = cert, CertificationExpiry = expiry
        };
        var w1 = W("EMP001", "Amit Singh", "Welder", fab, "Press Line 2", 3, true, DateTime.Today.AddDays(20));
        var w2 = W("EMP002", "Neha Verma", "Process Operator", chem, "Tank Farm", 2, true, DateTime.Today.AddMonths(8));
        var w3 = W("EMP003", "Gurpreet Gill", "Forklift Operator", ware, "Loading Bay 3", 1, false, null);
        var w4 = W("EMP004", "Manoj Yadav", "Maintenance Technician", maint, "Panel Room 1", 5, true, DateTime.Today.AddMonths(-1));
        var w5 = W("EMP005", "Sunita Rao", "Quality Inspector", fab, "Shop Floor A", 4, true, DateTime.Today.AddMonths(6));
        var w6 = W("EMP006", "Harjit Kaur", "Lab Technician", chem, "Plant B Lab", 2, true, DateTime.Today.AddMonths(4));
        db.Workers.AddRange(w1, w2, w3, w4, w5, w6);

        Incident I(string title, string desc, int daysAgo, string loc, IncidentSeverity sev, IncidentStatus st, Department d, Worker? w, User by) => new()
        {
            Title = title, Description = desc, IncidentDate = DateTime.Now.AddDays(-daysAgo), Location = loc,
            Severity = sev, Status = st, Department = d, Worker = w, ReportedBy = by
        };
        var i1 = I("Hand laceration while operating press", "Worker sustained a cut while clearing a jam without isolating the machine.", 12, "Press Line 2", IncidentSeverity.Medium, IncidentStatus.UnderInvestigation, fab, w1, officer);
        var i2 = I("Chemical splash - acid transfer", "Minor splash during manual transfer. Eye wash used immediately.", 5, "Tank Farm", IncidentSeverity.High, IncidentStatus.Reported, chem, w2, employee);
        var i3 = I("Near miss - forklift and pedestrian", "Forklift reversed without spotter; pedestrian stepped aside in time.", 30, "Loading Bay 3", IncidentSeverity.Low, IncidentStatus.Closed, ware, w3, employee);
        var i4 = I("Electrical panel fire (contained)", "Small fire in an overloaded control panel. Extinguished with CO2 extinguisher.", 60, "Panel Room 1", IncidentSeverity.Critical, IncidentStatus.Closed, maint, w4, admin);
        db.Incidents.AddRange(i1, i2, i3, i4,
            I("Slip on wet floor", "Spillage near wash bay, worker slipped, no injury.", 95, "Wash Bay", IncidentSeverity.Low, IncidentStatus.Closed, ware, w3, employee),
            I("Grinding spark - eye irritation", "Spark entered eye; safety glasses not worn.", 125, "Grinding Bay", IncidentSeverity.Medium, IncidentStatus.Closed, fab, w5, officer),
            I("Gas detector alarm", "H2S detector alarm during maintenance; area evacuated.", 155, "Plant B", IncidentSeverity.High, IncidentStatus.Closed, chem, w6, officer),
            I("Falling object near scaffold", "Tool dropped from scaffold; exclusion zone breached.", 200, "Block C", IncidentSeverity.Medium, IncidentStatus.Closed, ware, null, officer2),
            I("Burn from hot surface", "Contact with hot pipe without gloves.", 245, "Workshop D", IncidentSeverity.Medium, IncidentStatus.Closed, maint, w4, officer2),
            I("Noise exposure complaint", "Hearing protection not available at press line.", 300, "Press Line 1", IncidentSeverity.Low, IncidentStatus.Closed, fab, w1, officer));

        // Investigations (+ witnesses and CAPA)
        var inv1 = new Investigation
        {
            Incident = i1, InvestigatorUser = officer, Investigator = officer.FullName,
            RootCause = "Lockout/tagout procedure not followed.", ContributingFactors = "Time pressure; missing guard interlock.",
            CorrectiveAction = "Retrain on LOTO; install interlock on Press 2.",
            ResponsibleParty = "Shift supervisor - Press Line 2", ResponsibilityFinding = "Supervisor allowed jam clearing without isolation.",
            DueDate = DateTime.Today.AddDays(-2), Status = InvestigationStatus.InProgress
        };
        var inv2 = new Investigation
        {
            Incident = i4, InvestigatorUser = officer2, Investigator = officer2.FullName,
            RootCause = "Overloaded circuit.", ContributingFactors = "No thermal imaging schedule.",
            CorrectiveAction = "Quarterly thermography; load balancing.",
            ResponsibleParty = "Maintenance planning", ResponsibilityFinding = "Preventive maintenance schedule did not cover panel loading.",
            DueDate = DateTime.Today.AddDays(-40), Status = InvestigationStatus.Completed, CompletedOn = DateTime.Today.AddDays(-35)
        };
        db.Investigations.AddRange(inv1, inv2);

        db.WitnessStatements.AddRange(
            new WitnessStatement { Investigation = inv1, WitnessName = "Sunita Rao", Designation = "Quality Inspector", Statement = "I saw the operator reach in while the press was still powered." },
            new WitnessStatement { Investigation = inv1, WitnessName = "Ravi Kumar", Designation = "Helper", Statement = "The supervisor asked us to hurry because of the delivery deadline." });

        db.CapaActions.AddRange(
            new CapaAction { Investigation = inv1, Description = "Retrain all press operators on lockout/tagout.", AssignedTo = w5, DueDate = DateTime.Today.AddDays(-1), Status = CapaStatus.Pending },
            new CapaAction { Investigation = inv1, Description = "Install guard interlock on Press 2.", AssignedTo = w4, DueDate = DateTime.Today.AddDays(10), Status = CapaStatus.InProgress },
            new CapaAction { Investigation = inv2, Description = "Introduce quarterly thermography of control panels.", AssignedTo = w4, DueDate = DateTime.Today.AddDays(-30), Status = CapaStatus.Verified, CompletionNotes = "First survey done, panel loads balanced.", IssueResolved = true, VerifiedBy = officer2.FullName, VerifiedOn = DateTime.Today.AddDays(-28) });

        // Area inspections
        db.Inspections.AddRange(
            new Inspection { Department = fab, InspectorName = "Priya Sharma", InspectionDate = DateTime.Today.AddDays(-7), PpeCompliant = true, FireExitsClear = true, MachineGuarding = false, EmergencyEquipment = true, Housekeeping = true, SignageVisible = true, Remarks = "Guard missing on Press 2." },
            new Inspection { Department = chem, InspectorName = "Priya Sharma", InspectionDate = DateTime.Today.AddDays(-3), PpeCompliant = false, FireExitsClear = true, MachineGuarding = true, EmergencyEquipment = true, Housekeeping = false, SignageVisible = true, Remarks = "PPE lapses during transfers." },
            new Inspection { Department = ware, InspectorName = "Rakesh Mehta", InspectionDate = DateTime.Today.AddDays(-10), PpeCompliant = true, FireExitsClear = true, MachineGuarding = true, EmergencyEquipment = true, Housekeeping = true, SignageVisible = true },
            new Inspection { Department = maint, InspectorName = "Rakesh Mehta", InspectionDate = DateTime.Today.AddDays(-14), PpeCompliant = true, FireExitsClear = false, MachineGuarding = true, EmergencyEquipment = true, Housekeeping = true, SignageVisible = true, Remarks = "Fire exit partially blocked." });

        // PPE verification
        PpeCheck P(Worker w, int daysAgo, bool h, bool g, bool s, bool j, string by, string? rem = null) => new()
        {
            Worker = w, CheckDate = DateTime.Today.AddDays(-daysAgo), HelmetWorn = h, GlovesWorn = g,
            SafetyShoesWorn = s, SafetyJacketWorn = j, InspectorName = by, Remarks = rem
        };
        db.PpeChecks.AddRange(
            P(w1, 2, true, true, true, true, "Priya Sharma"),
            P(w2, 3, true, false, true, true, "Priya Sharma", "No chemical gloves during transfer."),
            P(w3, 4, false, true, true, false, "Rakesh Mehta", "No helmet or jacket on forklift."),
            P(w3, 11, true, true, false, true, "Rakesh Mehta", "Wearing sports shoes."),
            P(w4, 5, true, true, true, true, "Rakesh Mehta"),
            P(w5, 6, true, true, true, true, "Priya Sharma"),
            P(w6, 8, true, true, true, false, "Priya Sharma", "Jacket missing."),
            P(w1, 20, true, true, true, true, "Priya Sharma"));

        // Safety training
        var t1 = new TrainingSession { Title = "Fire Safety Basics", ScheduledOn = DateTime.Today.AddDays(-340), Trainer = "Fire Dept. Instructor", Location = "Training Hall", DurationHours = 4, ValidityMonths = 12 };
        var t2 = new TrainingSession { Title = "Lockout / Tagout", ScheduledOn = DateTime.Today.AddDays(-60), Trainer = "Priya Sharma", Location = "Shop Floor A", DurationHours = 3, ValidityMonths = 12 };
        var t3 = new TrainingSession { Title = "Chemical Handling & Spill Response", ScheduledOn = DateTime.Today.AddDays(7).AddHours(10), Trainer = "External Consultant", Location = "Plant B Conference Room", DurationHours = 6, ValidityMonths = 12 };
        db.TrainingSessions.AddRange(t1, t2, t3);

        TrainingAttendance A(TrainingSession t, Worker w, bool attended, bool passed) => new()
        {
            TrainingSession = t, Worker = w, Attended = attended, Passed = passed,
            CompletedOn = attended && passed ? t.ScheduledOn.Date : null,
            ExpiryDate = attended && passed ? t.ScheduledOn.Date.AddMonths(t.ValidityMonths) : null
        };
        db.TrainingAttendances.AddRange(
            A(t1, w1, true, true), A(t1, w2, true, true), A(t1, w3, false, false),
            A(t2, w1, true, true), A(t2, w5, true, true), A(t2, w4, true, false),
            A(t3, w2, false, false), A(t3, w6, false, false));

        db.SaveChanges();
    }
}
