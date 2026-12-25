using DemoMVC.ViewModels;

namespace DemoMVC.Services;

public interface IExamResultService
{
    Task<ExamResultListViewModel> SearchAsync(
        string? searchTerm,
        int? examSessionId,
        bool? isPassed,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<ExamResultFormViewModel?> GetFormAsync(int id, CancellationToken cancellationToken);

    Task<ExamResultRowViewModel?> GetRowAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<LookupOptionViewModel>> GetStudentOptionsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<LookupOptionViewModel>> GetExamSessionOptionsAsync(
        CancellationToken cancellationToken);

    Task<ExamResultWriteResult> CreateAsync(
        ExamResultFormViewModel form,
        CancellationToken cancellationToken);

    Task<ExamResultWriteResult> UpdateAsync(
        int id,
        ExamResultFormViewModel form,
        CancellationToken cancellationToken);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken);
}
