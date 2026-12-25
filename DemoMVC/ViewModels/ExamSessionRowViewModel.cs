using DemoMVC.Models;

namespace DemoMVC.ViewModels;

public sealed class ExamSessionRowViewModel
{
    public int Id { get; init; }

    public string SessionName { get; init; } = string.Empty;

    public DateOnly ExamDate { get; init; }

    public CertificateType CertificateType { get; init; }

    public decimal PassingScore { get; init; }

    public int ResultCount { get; init; }
}
