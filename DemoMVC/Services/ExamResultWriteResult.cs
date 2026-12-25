namespace DemoMVC.Services;

public sealed record ExamResultWriteResult(
    int? Id,
    bool NotFound,
    IReadOnlyDictionary<string, string[]> Errors)
{
    public bool IsValid => !NotFound && Errors.Count == 0;

    internal static ExamResultWriteResult Saved(int id) =>
        new(id, false, new Dictionary<string, string[]>());

    internal static ExamResultWriteResult Missing() =>
        new(null, true, new Dictionary<string, string[]>());

    internal static ExamResultWriteResult Invalid(Dictionary<string, List<string>> errors) =>
        new(
            null,
            false,
            errors.ToDictionary(
                entry => entry.Key,
                entry => entry.Value.ToArray(),
                StringComparer.OrdinalIgnoreCase));
}
