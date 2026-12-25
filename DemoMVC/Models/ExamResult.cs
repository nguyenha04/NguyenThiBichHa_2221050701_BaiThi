using System.ComponentModel.DataAnnotations;

namespace DemoMVC.Models;

public class ExamResult
{
    public int Id { get; set; }

    [Required]
    [StringLength(32)]
    public string StudentCode { get; set; } = string.Empty;

    public int ExamSessionId { get; set; }

    public decimal? ListeningScore { get; set; }

    public decimal? ReadingScore { get; set; }

    public decimal? SpeakingScore { get; set; }

    public decimal? WritingScore { get; set; }

    public decimal? TotalScore { get; set; }

    public bool IsPassed { get; set; }

    [StringLength(1000)]
    public string? Note { get; set; }

    public Student Student { get; set; } = null!;

    public ExamSession ExamSession { get; set; } = null!;
}
