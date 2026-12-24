using Microsoft.EntityFrameworkCore;

namespace Sunucu.Veritabani;

public class YarismaDbContext : DbContext
{
    public YarismaDbContext(DbContextOptions<YarismaDbContext> options) : base(options) { }

    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<QuizSession> QuizSessions => Set<QuizSession>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<QuestionOption> QuestionOptions => Set<QuestionOption>();
    public DbSet<TeamParticipant> TeamParticipants => Set<TeamParticipant>();
    public DbSet<AnswerRecord> AnswerRecords => Set<AnswerRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SystemSetting>()
            .HasIndex(s => s.Key)
            .IsUnique();

        modelBuilder.Entity<TeamParticipant>()
            .HasIndex(p => new { p.QuizSessionId, p.TeamCode })
            .IsUnique();

        modelBuilder.Entity<AnswerRecord>()
            .HasIndex(a => new { a.QuestionId, a.TeamParticipantId })
            .IsUnique();

        modelBuilder.Entity<Question>()
            .HasMany(q => q.Options)
            .WithOne(o => o.Question)
            .HasForeignKey(o => o.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
