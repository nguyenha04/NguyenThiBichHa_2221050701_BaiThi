using DemoMVC.Data;
using DemoMVC.Models;
using DemoMVC.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Services;

public sealed class ExamSessionService(ApplicationDbContext dbContext) : IExamSessionService
{
    public async Task<IReadOnlyList<ExamSessionRowViewModel>> GetAllAsync(
        CancellationToken cancellationToken) =>
        await dbContext.ExamSessions
            .AsNoTracking()
            .OrderByDescending(session => session.ExamDate)
            .ThenBy(session => session.SessionName)
            .Select(session => new ExamSessionRowViewModel
            {
                Id = session.Id,
                SessionName = session.SessionName,
                ExamDate = session.ExamDate,
                CertificateType = session.CertificateType,
                PassingScore = session.PassingScore,
                ResultCount = session.ExamResults.Count
            })
            .ToListAsync(cancellationToken);

    public Task<ExamSessionFormViewModel?> GetFormAsync(
        int id,
        CancellationToken cancellationToken) =>
        dbContext.ExamSessions
            .AsNoTracking()
            .Where(session => session.Id == id)
            .Select(session => new ExamSessionFormViewModel
            {
                Id = session.Id,
                SessionName = session.SessionName,
                ExamDate = session.ExamDate,
                CertificateType = session.CertificateType,
                PassingScore = session.PassingScore
            })
            .SingleOrDefaultAsync(cancellationToken);

    public Task<ExamSessionRowViewModel?> GetRowAsync(
        int id,
        CancellationToken cancellationToken) =>
        dbContext.ExamSessions
            .AsNoTracking()
            .Where(session => session.Id == id)
            .Select(session => new ExamSessionRowViewModel
            {
                Id = session.Id,
                SessionName = session.SessionName,
                ExamDate = session.ExamDate,
                CertificateType = session.CertificateType,
                PassingScore = session.PassingScore,
                ResultCount = session.ExamResults.Count
            })
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<int> CreateAsync(
        ExamSessionFormViewModel form,
        CancellationToken cancellationToken)
    {
        var session = new ExamSession();
        ApplyForm(session, form);
        dbContext.ExamSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);
        return session.Id;
    }

    public async Task<bool> UpdateAsync(
        int id,
        ExamSessionFormViewModel form,
        CancellationToken cancellationToken)
    {
        var session = await dbContext.ExamSessions
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (session is null)
        {
            return false;
        }

        ApplyForm(session, form);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<DeleteOperationResult> DeleteAsync(
        int id,
        CancellationToken cancellationToken)
    {
        var session = await dbContext.ExamSessions
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (session is null)
        {
            return new DeleteOperationResult(false, false);
        }

        var hasResults = await dbContext.ExamResults
            .AnyAsync(result => result.ExamSessionId == id, cancellationToken);

        if (hasResults)
        {
            return new DeleteOperationResult(true, true);
        }

        dbContext.ExamSessions.Remove(session);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new DeleteOperationResult(true, false);
    }

    private static void ApplyForm(ExamSession session, ExamSessionFormViewModel form)
    {
        session.SessionName = form.SessionName.Trim();
        session.ExamDate = form.ExamDate;
        session.CertificateType = form.CertificateType;
        session.PassingScore = form.PassingScore;
    }
}
