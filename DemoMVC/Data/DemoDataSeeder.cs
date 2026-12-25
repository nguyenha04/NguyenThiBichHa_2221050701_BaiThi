using DemoMVC.Models;
using DemoMVC.Services;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Data;

public static class DemoDataSeeder
{
    private const string ToeicSessionName = "DEMO - TOEIC 2026";
    private const string IeltsSessionName = "DEMO - IELTS 2026";
    private const string VstepSessionName = "DEMO - VSTEP 2026";

    public static async Task SeedAsync(
        ApplicationDbContext dbContext,
        IScoreCalculationService scoreCalculationService,
        CancellationToken cancellationToken = default)
    {
        var students = new[]
        {
            new Student
            {
                StudentCode = "DEMO-SV-001",
                FullName = "Nguyễn An",
                ClassName = "DEMO-CNTT-01",
                Major = "Công nghệ thông tin"
            },
            new Student
            {
                StudentCode = "DEMO-SV-002",
                FullName = "Trần Bình",
                ClassName = "DEMO-CNTT-01",
                Major = "Công nghệ thông tin"
            },
            new Student
            {
                StudentCode = "DEMO-SV-003",
                FullName = "Lê Chi",
                ClassName = "DEMO-NNA-01",
                Major = "Ngôn ngữ Anh"
            }
        };

        foreach (var student in students)
        {
            if (!await dbContext.Students.AnyAsync(
                    item => item.StudentCode == student.StudentCode,
                    cancellationToken))
            {
                dbContext.Students.Add(student);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var sessions = new[]
        {
            new ExamSession
            {
                SessionName = ToeicSessionName,
                ExamDate = new DateOnly(2026, 12, 1),
                CertificateType = CertificateType.TOEIC,
                PassingScore = 700
            },
            new ExamSession
            {
                SessionName = IeltsSessionName,
                ExamDate = new DateOnly(2026, 12, 8),
                CertificateType = CertificateType.IELTS,
                PassingScore = 6.5m
            },
            new ExamSession
            {
                SessionName = VstepSessionName,
                ExamDate = new DateOnly(2026, 12, 15),
                CertificateType = CertificateType.VSTEP,
                PassingScore = 5m
            }
        };

        foreach (var session in sessions)
        {
            if (!await dbContext.ExamSessions.AnyAsync(
                    item => item.SessionName == session.SessionName,
                    cancellationToken))
            {
                dbContext.ExamSessions.Add(session);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        var sessionIds = await dbContext.ExamSessions
            .Where(session =>
                session.SessionName == ToeicSessionName ||
                session.SessionName == IeltsSessionName ||
                session.SessionName == VstepSessionName)
            .ToDictionaryAsync(session => session.SessionName, session => session.Id, cancellationToken);

        var results = new[]
        {
            new DemoResult("DEMO-SV-001", ToeicSessionName, 400, 300, null, null, "TOEIC đạt đúng ngưỡng 700."),
            new DemoResult("DEMO-SV-002", ToeicSessionName, 400, 299, null, null, "TOEIC thấp hơn ngưỡng 1 điểm."),
            new DemoResult("DEMO-SV-003", ToeicSessionName, 0, 0, null, null, "TOEIC điểm 0."),
            new DemoResult("DEMO-SV-001", IeltsSessionName, 6.5m, 6.5m, 6m, 6m, "IELTS trung bình 6.25, làm tròn thành 6.5."),
            new DemoResult("DEMO-SV-002", IeltsSessionName, 6m, 6m, 6m, 6m, "IELTS thấp hơn ngưỡng."),
            new DemoResult("DEMO-SV-003", IeltsSessionName, 0, 0, 0, 0, "IELTS điểm 0."),
            new DemoResult("DEMO-SV-001", VstepSessionName, 4m, 5m, 6m, 5m, "VSTEP trung bình đúng ngưỡng 5."),
            new DemoResult("DEMO-SV-002", VstepSessionName, 4m, 5m, 4m, 5m, "VSTEP thấp hơn ngưỡng."),
            new DemoResult("DEMO-SV-003", VstepSessionName, 0, 0, 0, 0, "VSTEP điểm 0.")
        };

        foreach (var seed in results)
        {
            var examSessionId = sessionIds[seed.SessionName];
            var alreadySeeded = await dbContext.ExamResults.AnyAsync(
                result => result.StudentCode == seed.StudentCode &&
                          result.ExamSessionId == examSessionId,
                cancellationToken);

            if (alreadySeeded)
            {
                continue;
            }

            var session = sessions.Single(item => item.SessionName == seed.SessionName);
            var calculation = scoreCalculationService.Calculate(
                session.CertificateType,
                session.PassingScore,
                seed.Listening,
                seed.Reading,
                seed.Speaking,
                seed.Writing);

            if (!calculation.IsValid)
            {
                throw new InvalidOperationException(
                    $"Demo seed scores are invalid for {seed.StudentCode} / {seed.SessionName}.");
            }

            dbContext.ExamResults.Add(new ExamResult
            {
                StudentCode = seed.StudentCode,
                ExamSessionId = examSessionId,
                ListeningScore = seed.Listening,
                ReadingScore = seed.Reading,
                SpeakingScore = seed.Speaking,
                WritingScore = seed.Writing,
                TotalScore = calculation.TotalScore,
                IsPassed = calculation.IsPassed,
                Note = seed.Note
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private sealed record DemoResult(
        string StudentCode,
        string SessionName,
        decimal? Listening,
        decimal? Reading,
        decimal? Speaking,
        decimal? Writing,
        string Note);
}
