using DemoMVC.Models;

namespace DemoMVC.Services;

public sealed class ScoreCalculationService : IScoreCalculationService
{
    public ScoreCalculationResult Calculate(
        CertificateType certificateType,
        decimal passingScore,
        decimal? listening,
        decimal? reading,
        decimal? speaking,
        decimal? writing)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        var maximumTotal = certificateType switch
        {
            CertificateType.TOEIC => 990m,
            CertificateType.IELTS => 9m,
            CertificateType.VSTEP => 10m,
            _ => (decimal?)null
        };

        if (maximumTotal is null)
        {
            AddError(errors, nameof(CertificateType), "Loại chứng chỉ không hợp lệ.");
            return ScoreCalculationResult.Failure(errors);
        }

        if (passingScore < 0 || passingScore > maximumTotal.Value)
        {
            AddError(errors, nameof(ExamSession.PassingScore),
                $"Điểm đạt phải nằm trong khoảng 0 đến {maximumTotal.Value}.");
        }

        switch (certificateType)
        {
            case CertificateType.TOEIC:
                ValidateSkill(errors, listening, nameof(ExamResult.ListeningScore), 0, 495, requiresWholeNumber: true);
                ValidateSkill(errors, reading, nameof(ExamResult.ReadingScore), 0, 495, requiresWholeNumber: true);
                break;

            case CertificateType.IELTS:
                ValidateSkill(errors, listening, nameof(ExamResult.ListeningScore), 0, 9, halfBandOnly: true);
                ValidateSkill(errors, reading, nameof(ExamResult.ReadingScore), 0, 9, halfBandOnly: true);
                ValidateSkill(errors, speaking, nameof(ExamResult.SpeakingScore), 0, 9, halfBandOnly: true);
                ValidateSkill(errors, writing, nameof(ExamResult.WritingScore), 0, 9, halfBandOnly: true);
                break;

            case CertificateType.VSTEP:
                ValidateSkill(errors, listening, nameof(ExamResult.ListeningScore), 0, 10);
                ValidateSkill(errors, reading, nameof(ExamResult.ReadingScore), 0, 10);
                ValidateSkill(errors, speaking, nameof(ExamResult.SpeakingScore), 0, 10);
                ValidateSkill(errors, writing, nameof(ExamResult.WritingScore), 0, 10);
                break;
        }

        if (errors.Count > 0)
        {
            return ScoreCalculationResult.Failure(errors);
        }

        var totalScore = certificateType switch
        {
            CertificateType.TOEIC => listening!.Value + reading!.Value,
            CertificateType.IELTS => decimal.Round(
                (listening!.Value + reading!.Value + speaking!.Value + writing!.Value) / 4m * 2m,
                0,
                MidpointRounding.AwayFromZero) / 2m,
            CertificateType.VSTEP =>
                (listening!.Value + reading!.Value + speaking!.Value + writing!.Value) / 4m,
            _ => throw new InvalidOperationException("Certificate type was validated before calculation.")
        };

        return ScoreCalculationResult.Success(totalScore, passingScore);
    }

    private static void ValidateSkill(
        Dictionary<string, List<string>> errors,
        decimal? score,
        string fieldName,
        decimal minimum,
        decimal maximum,
        bool requiresWholeNumber = false,
        bool halfBandOnly = false)
    {
        if (score is null)
        {
            AddError(errors, fieldName, "Kỹ năng này là bắt buộc cho chứng chỉ đã chọn.");
            return;
        }

        if (score < minimum || score > maximum)
        {
            AddError(errors, fieldName, $"Điểm phải nằm trong khoảng {minimum} đến {maximum}.");
            return;
        }

        if (requiresWholeNumber && decimal.Truncate(score.Value) != score.Value)
        {
            AddError(errors, fieldName, "Điểm TOEIC phải là số nguyên.");
        }
        else if (halfBandOnly && score.Value % 0.5m != 0)
        {
            AddError(errors, fieldName, "Điểm IELTS phải theo bước band 0,5.");
        }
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
