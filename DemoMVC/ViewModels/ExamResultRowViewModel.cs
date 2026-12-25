using DemoMVC.Models;

namespace DemoMVC.ViewModels;

public sealed class ExamResultRowViewModel
{
    public int Id { get; init; }

    public string StudentCode { get; init; } = string.Empty;

    public string StudentName { get; init; } = string.Empty;

    public string? ClassName { get; init; }

    public string SessionName { get; init; } = string.Empty;

    public CertificateType CertificateType { get; init; }

    public decimal? TotalScore { get; init; }

    public bool IsPassed { get; init; }
}
