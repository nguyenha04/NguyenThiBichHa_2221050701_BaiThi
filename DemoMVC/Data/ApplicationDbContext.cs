using DemoMVC.Models;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<Student> Students => Set<Student>();

    public DbSet<ExamSession> ExamSessions => Set<ExamSession>();

    public DbSet<ExamResult> ExamResults => Set<ExamResult>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Student>(entity =>
        {
            entity.HasKey(student => student.StudentCode);
            entity.Property(student => student.StudentCode).HasMaxLength(32);
            entity.Property(student => student.FullName).HasMaxLength(150).IsRequired();
            entity.Property(student => student.ClassName).HasMaxLength(100);
            entity.Property(student => student.Major).HasMaxLength(150);
            entity.HasIndex(student => student.FullName);
        });

        modelBuilder.Entity<ExamSession>(entity =>
        {
            entity.Property(session => session.SessionName).HasMaxLength(150).IsRequired();
            entity.Property(session => session.PassingScore).HasPrecision(8, 4);
            entity.HasIndex(session => session.ExamDate);
        });

        modelBuilder.Entity<ExamResult>(entity =>
        {
            entity.Property(result => result.ListeningScore).HasPrecision(6, 2);
            entity.Property(result => result.ReadingScore).HasPrecision(6, 2);
            entity.Property(result => result.SpeakingScore).HasPrecision(6, 2);
            entity.Property(result => result.WritingScore).HasPrecision(6, 2);
            entity.Property(result => result.TotalScore).HasPrecision(8, 4);
            entity.Property(result => result.Note).HasMaxLength(1000);
            entity.HasIndex(result => result.StudentCode);
            entity.HasIndex(result => result.ExamSessionId);

            entity.HasOne(result => result.Student)
                .WithMany(student => student.ExamResults)
                .HasForeignKey(result => result.StudentCode)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(result => result.ExamSession)
                .WithMany(session => session.ExamResults)
                .HasForeignKey(result => result.ExamSessionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
