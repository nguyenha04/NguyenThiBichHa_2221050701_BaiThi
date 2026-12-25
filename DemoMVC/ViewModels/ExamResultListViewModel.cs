using Microsoft.AspNetCore.Mvc.Rendering;

namespace DemoMVC.ViewModels;

public sealed class ExamResultListViewModel
{
    public IReadOnlyList<ExamResultRowViewModel> Results { get; init; } =
        Array.Empty<ExamResultRowViewModel>();

    public string? SearchTerm { get; init; }

    public int? ExamSessionId { get; init; }

    public bool? IsPassed { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 10;

    public int TotalRecords { get; init; }

    public int PassedCount { get; init; }

    public int FailedCount { get; init; }

    public decimal PassRate { get; init; }

    public decimal AverageScore { get; init; }

    public IReadOnlyList<SelectListItem> ExamSessions { get; init; } =
        Array.Empty<SelectListItem>();
}
