using DemoMVC.Models;

namespace DemoMVC.Services;

public interface IScoreCalculationService
{
    ScoreCalculationResult Calculate(
        CertificateType certificateType,
        decimal passingScore,
        decimal? listening,
        decimal? reading,
        decimal? speaking,
        decimal? writing);
}

public sealed record ScoreCalculationResult(
    decimal? TotalScore,
    bool IsPassed,
    IReadOnlyDictionary<string, string[]> Errors)
{
    public bool IsValid => Errors.Count == 0;

    internal static ScoreCalculationResult Success(decimal totalScore, decimal passingScore) =>
        new(totalScore, totalScore >= passingScore, new Dictionary<string, string[]>());

    internal static ScoreCalculationResult Failure(Dictionary<string, List<string>> errors) =>
        new(
            null,
            false,
            errors.ToDictionary(
                entry => entry.Key,
                entry => entry.Value.ToArray(),
                StringComparer.OrdinalIgnoreCase));
}
