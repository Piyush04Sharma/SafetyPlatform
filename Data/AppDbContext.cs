using Microsoft.EntityFrameworkCore;
using SafetyPlatform.Models;

namespace SafetyPlatform.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Worker> Workers => Set<Worker>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<Investigation> Investigations => Set<Investigation>();
    public DbSet<Inspection> Inspections => Set<Inspection>();
    public DbSet<Evidence> Evidences => Set<Evidence>();
    public DbSet<WitnessStatement> WitnessStatements => Set<WitnessStatement>();
    public DbSet<CapaAction> CapaActions => Set<CapaAction>();
    public DbSet<PpeCheck> PpeChecks => Set<PpeCheck>();
    public DbSet<TrainingSession> TrainingSessions => Set<TrainingSession>();
    public DbSet<TrainingAttendance> TrainingAttendances => Set<TrainingAttendance>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Email).IsUnique();
        b.Entity<Worker>().HasIndex(w => w.EmployeeCode).IsUnique();

        b.Entity<Incident>().Property(i => i.Severity).HasConversion<string>().HasMaxLength(20);
        b.Entity<Incident>().Property(i => i.Status).HasConversion<string>().HasMaxLength(30);
        b.Entity<Investigation>().Property(i => i.Status).HasConversion<string>().HasMaxLength(20);

        b.Entity<Worker>().HasOne(w => w.Department).WithMany(d => d.Workers)
            .HasForeignKey(w => w.DepartmentId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Incident>().HasOne(i => i.Department).WithMany()
            .HasForeignKey(i => i.DepartmentId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Incident>().HasOne(i => i.Worker).WithMany()
            .HasForeignKey(i => i.WorkerId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Incident>().HasOne(i => i.ReportedBy).WithMany()
            .HasForeignKey(i => i.ReportedByUserId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<Investigation>().HasOne(i => i.Incident).WithMany(x => x.Investigations)
            .HasForeignKey(i => i.IncidentId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<Inspection>().HasOne(i => i.Department).WithMany()
            .HasForeignKey(i => i.DepartmentId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Investigation>().HasOne(i => i.InvestigatorUser).WithMany()
            .HasForeignKey(i => i.InvestigatorUserId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Evidence>().HasOne(e => e.Incident).WithMany(i => i.Evidences)
            .HasForeignKey(e => e.IncidentId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<WitnessStatement>().HasOne(w => w.Investigation).WithMany(i => i.WitnessStatements)
            .HasForeignKey(w => w.InvestigationId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<CapaAction>().Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
        b.Entity<CapaAction>().HasOne(c => c.Investigation).WithMany(i => i.CapaActions)
            .HasForeignKey(c => c.InvestigationId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<CapaAction>().HasOne(c => c.AssignedTo).WithMany()
            .HasForeignKey(c => c.AssignedToWorkerId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<PpeCheck>().HasOne(p => p.Worker).WithMany()
            .HasForeignKey(p => p.WorkerId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<TrainingAttendance>().HasIndex(a => new { a.TrainingSessionId, a.WorkerId }).IsUnique();
        b.Entity<TrainingAttendance>().HasOne(a => a.TrainingSession).WithMany(t => t.Attendances)
            .HasForeignKey(a => a.TrainingSessionId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<TrainingAttendance>().HasOne(a => a.Worker).WithMany()
            .HasForeignKey(a => a.WorkerId).OnDelete(DeleteBehavior.Cascade);
    }
}
