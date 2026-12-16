namespace UniversalSamsungDebloater.Models;

public sealed record ProcessResult(
    int ExitCode,
    string StandardOutput,
    string StandardError,
    bool TimedOut)
{
    public string CombinedOutput => string.Join("\n", new[] { StandardOutput, StandardError }
        .Where(value => !string.IsNullOrWhiteSpace(value)));
}
