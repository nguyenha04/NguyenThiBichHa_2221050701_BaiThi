using DemoMVC.ViewModels;

namespace DemoMVC.Services;

public interface IExamSessionService
{
    Task<IReadOnlyList<ExamSessionRowViewModel>> GetAllAsync(CancellationToken cancellationToken);

    Task<ExamSessionFormViewModel?> GetFormAsync(int id, CancellationToken cancellationToken);

    Task<ExamSessionRowViewModel?> GetRowAsync(int id, CancellationToken cancellationToken);

    Task<int> CreateAsync(ExamSessionFormViewModel form, CancellationToken cancellationToken);

    Task<bool> UpdateAsync(int id, ExamSessionFormViewModel form, CancellationToken cancellationToken);

    Task<DeleteOperationResult> DeleteAsync(int id, CancellationToken cancellationToken);
}
