internal static class ConfigurationValue
{
    public static bool IsConfigured(string? value) =>
        !string.IsNullOrWhiteSpace(value) &&
        !value.TrimStart().StartsWith("ADD YOUR GOOGLE YOUTUBE DATA V3 ", StringComparison.OrdinalIgnoreCase);
}
