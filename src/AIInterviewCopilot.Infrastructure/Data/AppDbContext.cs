using AIInterviewCopilot.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AIInterviewCopilot.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<Resume> Resumes => Set<Resume>();
    public DbSet<JobDescription> JobDescriptions => Set<JobDescription>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectDocument> ProjectDocuments => Set<ProjectDocument>();
    public DbSet<InterviewSession> InterviewSessions => Set<InterviewSession>();
    public DbSet<TranscriptSegment> TranscriptSegments => Set<TranscriptSegment>();
    public DbSet<InterviewQuestion> InterviewQuestions => Set<InterviewQuestion>();
    public DbSet<GeneratedAnswer> GeneratedAnswers => Set<GeneratedAnswer>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<HotkeyConfig> Hotkeys => Set<HotkeyConfig>();
    public DbSet<ContextMemory> ContextMemories => Set<ContextMemory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // AppSettings
        modelBuilder.Entity<AppSetting>()
            .HasIndex(s => s.Key)
            .IsUnique();

        // HotkeyConfig
        modelBuilder.Entity<HotkeyConfig>()
            .HasIndex(h => h.ActionName)
            .IsUnique();

        // TranscriptSegments
        modelBuilder.Entity<TranscriptSegment>()
            .HasIndex(t => new { t.InterviewSessionId, t.TimestampUtc });

        // InterviewQuestions
        modelBuilder.Entity<InterviewQuestion>()
            .HasIndex(q => new { q.InterviewSessionId, q.SequenceNumber });

        modelBuilder.Entity<InterviewQuestion>()
            .HasOne(q => q.ParentQuestion)
            .WithMany()
            .HasForeignKey(q => q.ParentQuestionId)
            .OnDelete(DeleteBehavior.Restrict);

        // GeneratedAnswers
        modelBuilder.Entity<GeneratedAnswer>()
            .HasIndex(a => a.InterviewQuestionId);

        // Projects
        modelBuilder.Entity<Project>()
            .HasMany(p => p.Documents)
            .WithOne(d => d.Project)
            .HasForeignKey(d => d.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        // Resumes
        modelBuilder.Entity<Resume>()
            .HasOne(r => r.UserProfile)
            .WithMany(u => u.Resumes)
            .HasForeignKey(r => r.UserProfileId)
            .OnDelete(DeleteBehavior.Cascade);

        // InterviewSession
        modelBuilder.Entity<InterviewSession>()
            .HasMany(s => s.TranscriptSegments)
            .WithOne(t => t.InterviewSession!)
            .HasForeignKey(t => t.InterviewSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InterviewSession>()
            .HasMany(s => s.Questions)
            .WithOne(q => q.InterviewSession!)
            .HasForeignKey(q => q.InterviewSessionId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InterviewSession>()
            .HasMany(s => s.ContextMemories)
            .WithOne(c => c.InterviewSession!)
            .HasForeignKey(c => c.InterviewSessionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
