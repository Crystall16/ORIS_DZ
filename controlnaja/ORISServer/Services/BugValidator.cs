namespace MyServer.Services;

public static class BugValidator
{
    public static readonly string[] AllowedSeverities = { "low", "medium", "critical" };
    public static readonly string[] AllowedStatuses = { "open", "resolved" };

    public static bool IsValidDescription(string? description) =>
        !string.IsNullOrWhiteSpace(description) &&
        description.Length >= 10 &&
        description.Length <= 200;

    public static bool IsValidSeverity(string? severity) =>
        !string.IsNullOrWhiteSpace(severity) &&
        AllowedSeverities.Contains(severity, StringComparer.OrdinalIgnoreCase);

    public static bool IsValidStatus(string? status) =>
        !string.IsNullOrWhiteSpace(status) &&
        AllowedStatuses.Contains(status, StringComparer.OrdinalIgnoreCase);
}
