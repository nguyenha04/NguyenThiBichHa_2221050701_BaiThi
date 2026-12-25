namespace DemoMVC.Services;

public sealed record DeleteOperationResult(bool Found, bool HasDependents);
