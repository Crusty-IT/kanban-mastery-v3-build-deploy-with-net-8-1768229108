namespace KanbanApp.Backend.Endpoints;

public static class RequestValidation
{
    public static string? RequiredText(string? value, string label, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return $"{label} cannot be empty.";
        if (value.Length > maxLength) return $"{label} cannot exceed {maxLength} characters.";
        return null;
    }
}
