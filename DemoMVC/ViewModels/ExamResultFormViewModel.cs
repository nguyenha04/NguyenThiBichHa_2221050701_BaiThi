using System.ComponentModel.DataAnnotations;

namespace DemoMVC.ViewModels;

public sealed class ExamResultFormViewModel
{
    [Required(ErrorMessage = "Vui lòng chọn sinh viên.")]
    [StringLength(32)]
    public string StudentCode { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Vui lòng chọn đợt thi.")]
    public int ExamSessionId { get; set; }

    public decimal? ListeningScore { get; set; }

    public decimal? ReadingScore { get; set; }

    public decimal? SpeakingScore { get; set; }

    public decimal? WritingScore { get; set; }

    [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1000 ký tự.")]
    public string? Note { get; set; }
}
