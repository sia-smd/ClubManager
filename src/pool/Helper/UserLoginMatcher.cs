using pool.Models;

namespace pool.Helper;

public static class UserLoginMatcher
{
    public static bool Matches(User user, string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var trimmed = input.Trim();
        var inputAsciiDigits = InputNormalizer.NormalizeDigits(trimmed);

        if (!string.IsNullOrWhiteSpace(user.Username))
        {
            var storedUsername = user.Username.Trim();
            if (string.Equals(storedUsername, trimmed, StringComparison.OrdinalIgnoreCase))
                return true;

            if (string.Equals(
                    InputNormalizer.NormalizeDigits(storedUsername),
                    inputAsciiDigits,
                    StringComparison.OrdinalIgnoreCase))
                return true;
        }

        var loginDigits = LoginIdentifierNormalizer.Normalize(trimmed);
        if (string.IsNullOrEmpty(loginDigits))
            return false;

        return LoginIdentifierNormalizer.AreEquivalent(user.Mobile, loginDigits)
               || LoginIdentifierNormalizer.AreEquivalent(user.NationalId, loginDigits)
               || LoginIdentifierNormalizer.AreEquivalent(user.Username, loginDigits);
    }
}
