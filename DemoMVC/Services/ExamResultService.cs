using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Services;

public sealed class ExamResultService(
    ApplicationDbContext dbContext,
    IScoreCalculationService scoreCalculationService) : IExamResultService
{
    public async Task<ExamResultListViewModel> SearchAsync(
        string? searchTerm,
        int? examSessionId,
        bool? isPassed,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        searchTerm = string.IsNullOrWhiteSpace(searchTerm) ? null : searchTerm.Trim();
        examSessionId = examSessionId > 0 ? examSessionId : null;
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = dbContext.ExamResults
            .AsNoTracking()
            .Include(result => result.Student)
            .Include(result => result.ExamSession)
            .AsQueryable();

        if (searchTerm is not null)
        {
            query = query.Where(result =>
                result.StudentCode.Contains(searchTerm) ||
                result.Student.FullName.Contains(searchTerm));
        }

        if (examSessionId.HasValue)
        {
            query = query.Where(result => result.ExamSessionId == examSessionId.Value);
        }

        if (isPassed.HasValue)
        {
            query = query.Where(result => result.IsPassed == isPassed.Value);
        }

        var totalRecords = await query.CountAsync(cancellationToken);
        var passedCount = await query.CountAsync(result => result.IsPassed, cancellationToken);
        var failedCount = totalRecords - passedCount;
        var averageScore = await query
            .AverageAsync(result => result.TotalScore, cancellationToken) ?? 0m;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalRecords / (double)pageSize));
        page = Math.Min(page, totalPages);

        var results = await query
            .OrderByDescending(result => result.ExamSession.ExamDate)
            .ThenBy(result => result.Student.FullName)
            .ThenBy(result => result.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(result => new ExamResultRowViewModel
            {
                Id = result.Id,
                StudentCode = result.StudentCode,
                StudentName = result.Student.FullName,
                ClassName = result.Student.ClassName,
                SessionName = result.ExamSession.SessionName,
                CertificateType = result.ExamSession.CertificateType,
                TotalScore = result.TotalScore,
                IsPassed = result.IsPassed
            })
            .ToListAsync(cancellationToken);

        var sessions = await dbContext.ExamSessions
            .AsNoTracking()
            .OrderByDescending(session => session.ExamDate)
            .Select(session => new { session.Id, session.SessionName })
            .ToListAsync(cancellationToken);
        var sessionOptions = sessions
            .Select(session => new SelectListItem
            {
                Value = session.Id.ToString(),
                Text = session.SessionName
            })
            .ToList();

        return new ExamResultListViewModel
        {
            Results = results,
            SearchTerm = searchTerm,
            ExamSessionId = examSessionId,
            IsPassed = isPassed,
            Page = page,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            PassedCount = passedCount,
            FailedCount = failedCount,
            PassRate = totalRecords == 0 ? 0m : decimal.Round(passedCount * 100m / totalRecords, 1),
            AverageScore = decimal.Round(averageScore, 2),
            ExamSessions = sessionOptions
        };
    }

    public Task<ExamResultFormViewModel?> GetFormAsync(
        int id,
        CancellationToken cancellationToken) =>
        dbContext.ExamResults
            .AsNoTracking()
            .Where(result => result.Id == id)
            .Select(result => new ExamResultFormViewModel
            {
                StudentCode = result.StudentCode,
                ExamSessionId = result.ExamSessionId,
                ListeningScore = result.ListeningScore,
                ReadingScore = result.ReadingScore,
                SpeakingScore = result.SpeakingScore,
                WritingScore = result.WritingScore,
                Note = result.Note
            })
            .SingleOrDefaultAsync(cancellationToken);

    public Task<ExamResultRowViewModel?> GetRowAsync(
        int id,
        CancellationToken cancellationToken) =>
        dbContext.ExamResults
            .AsNoTracking()
            .Where(result => result.Id == id)
            .Select(result => new ExamResultRowViewModel
            {
                Id = result.Id,
                StudentCode = result.StudentCode,
                StudentName = result.Student.FullName,
                ClassName = result.Student.ClassName,
                SessionName = result.ExamSession.SessionName,
                CertificateType = result.ExamSession.CertificateType,
                TotalScore = result.TotalScore,
                IsPassed = result.IsPassed
            })
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<LookupOptionViewModel>> GetStudentOptionsAsync(
        CancellationToken cancellationToken)
    {
        var students = await dbContext.Students
            .AsNoTracking()
            .OrderBy(student => student.FullName)
            .Select(student => new
            {
                student.StudentCode,
                student.FullName
            })
            .ToListAsync(cancellationToken);

        return students
            .Select(student => new LookupOptionViewModel(
                student.StudentCode,
                $"{student.FullName} ({student.StudentCode})"))
            .ToList();
    }

    public async Task<IReadOnlyList<LookupOptionViewModel>> GetExamSessionOptionsAsync(
        CancellationToken cancellationToken)
    {
        var sessions = await dbContext.ExamSessions
            .AsNoTracking()
            .OrderByDescending(session => session.ExamDate)
            .Select(session => new { session.Id, session.SessionName })
            .ToListAsync(cancellationToken);

        return sessions
            .Select(session => new LookupOptionViewModel(
                session.Id.ToString(),
                session.SessionName))
            .ToList();
    }

    public Task<ExamResultWriteResult> CreateAsync(
        ExamResultFormViewModel form,
        CancellationToken cancellationToken) =>
        SaveAsync(null, form, cancellationToken);

    public Task<ExamResultWriteResult> UpdateAsync(
        int id,
        ExamResultFormViewModel form,
        CancellationToken cancellationToken) =>
        SaveAsync(id, form, cancellationToken);

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var result = await dbContext.ExamResults
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (result is null)
        {
            return false;
        }

        dbContext.ExamResults.Remove(result);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    private async Task<ExamResultWriteResult> SaveAsync(
        int? id,
        ExamResultFormViewModel form,
        CancellationToken cancellationToken)
    {
        ExamResult? result = null;
        if (id.HasValue)
        {
            result = await dbContext.ExamResults
                .SingleOrDefaultAsync(item => item.Id == id.Value, cancellationToken);

            if (result is null)
            {
                return ExamResultWriteResult.Missing();
            }
        }

        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        var studentCode = form.StudentCode.Trim();
        var studentExists = await dbContext.Students
            .AnyAsync(student => student.StudentCode == studentCode, cancellationToken);
        if (!studentExists)
        {
            AddError(errors, nameof(form.StudentCode), "Không tìm thấy sinh viên đã chọn.");
        }

        var examSession = await dbContext.ExamSessions
            .SingleOrDefaultAsync(session => session.Id == form.ExamSessionId, cancellationToken);
        if (examSession is null)
        {
            AddError(errors, nameof(form.ExamSessionId), "Không tìm thấy đợt thi đã chọn.");
        }

        if (errors.Count > 0)
        {
            return ExamResultWriteResult.Invalid(errors);
        }

        var scoreResult = scoreCalculationService.Calculate(
            examSession!.CertificateType,
            examSession.PassingScore,
            form.ListeningScore,
            form.ReadingScore,
            form.SpeakingScore,
            form.WritingScore);

        if (!scoreResult.IsValid)
        {
            foreach (var (field, messages) in scoreResult.Errors)
            {
                foreach (var message in messages)
                {
                    AddError(errors, field, message);
                }
            }

            return ExamResultWriteResult.Invalid(errors);
        }

        result ??= new ExamResult();
        result.StudentCode = studentCode;
        result.ExamSessionId = form.ExamSessionId;
        result.ListeningScore = form.ListeningScore;
        result.ReadingScore = form.ReadingScore;
        result.SpeakingScore = form.SpeakingScore;
        result.WritingScore = form.WritingScore;
        result.TotalScore = scoreResult.TotalScore;
        result.IsPassed = scoreResult.IsPassed;
        result.Note = form.Note;

        if (!id.HasValue)
        {
            dbContext.ExamResults.Add(result);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return ExamResultWriteResult.Saved(result.Id);
    }

    private static void AddError(
        Dictionary<string, List<string>> errors,
        string fieldName,
        string message)
    {
        if (!errors.TryGetValue(fieldName, out var messages))
        {
            messages = new List<string>();
            errors[fieldName] = messages;
        }

        messages.Add(message);
    }
}
