namespace ProMan.Application.Features.Auth;

public static class PasswordPolicy
{
    private static readonly char[] SpecialCharacters = "!@#$%^&*()_+-=[]{};':\"\\|,.<>/?`~".ToCharArray();

    public static string? GetFailureMessage(string password)
    {
        var missingRequirements = new List<string>();

        if (password.Length < 8 || password.Length > 128)
            missingRequirements.Add("8-128 characters");

        if (!password.Any(char.IsUpper))
            missingRequirements.Add("uppercase letter");

        if (!password.Any(char.IsLower))
            missingRequirements.Add("lowercase letter");

        if (!password.Any(char.IsDigit))
            missingRequirements.Add("digit");

        if (!password.Any(character => SpecialCharacters.Contains(character)))
            missingRequirements.Add("special character");

        return missingRequirements.Count == 0
            ? null
            : $"Missing: {string.Join(", ", missingRequirements)}";
    }
}
