using System.ComponentModel.DataAnnotations.Schema;

namespace Sunucu.Veritabani;

public class SystemSetting
{
    public int Id { get; set; }
    public string Key { get; set; } = "Global";
    public string JsonValue { get; set; } = string.Empty;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class QuizSession
{
    public int Id { get; set; }
    public string OdaKodu { get; set; } = string.Empty;
    public DateTime OlusturulmaUtc { get; set; } = DateTime.UtcNow;
    public int Durum { get; set; }
    public List<TeamParticipant> Katilimcilar { get; set; } = new();
    public List<AnswerRecord> Cevaplar { get; set; } = new();
}

public class Question
{
    public int Id { get; set; }
    public int OrderIndex { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public int DurationSeconds { get; set; } = 20;
    public int BasePoints { get; set; } = 100;
    public List<QuestionOption> Options { get; set; } = new();
}

public class QuestionOption
{
    public int Id { get; set; }
    public int QuestionId { get; set; }
    public Question? Question { get; set; }
    public string Letter { get; set; } = "A";
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
}

[Table("Participants")]
public class TeamParticipant
{
    public int Id { get; set; }
    public int QuizSessionId { get; set; }
    public QuizSession? QuizSession { get; set; }

    [Column("StudentCode")]
    public string TeamCode { get; set; } = string.Empty;

    [Column("DisplayName")]
    public string TeamName { get; set; } = string.Empty;

    public int TotalPoints { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public long TotalReactionMs { get; set; }
    public DateTime JoinedAtUtc { get; set; } = DateTime.UtcNow;
}

public class AnswerRecord
{
    public int Id { get; set; }
    public int QuizSessionId { get; set; }
    public QuizSession? QuizSession { get; set; }
    public int QuestionId { get; set; }

    [Column("ParticipantId")]
    public int TeamParticipantId { get; set; }
    public TeamParticipant? TeamParticipant { get; set; }

    public string SelectedLetter { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public long ReactionTimeMs { get; set; }
    public int AwardedPoints { get; set; }
    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
}
