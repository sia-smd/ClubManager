using pool.Models;

namespace pool.Helper;

public static class UserIdentityMatcher
{
    public static bool MatchesAnyIdentifier(User user, string? nationalId, string? mobile)
    {
        if (LoginIdentifierNormalizer.AreEquivalent(user.Mobile, mobile))
            return true;

        if (LoginIdentifierNormalizer.AreEquivalent(user.Username, mobile))
            return true;

        if (LoginIdentifierNormalizer.AreEquivalent(user.NationalId, mobile))
            return true;

        if (LoginIdentifierNormalizer.AreEquivalent(user.NationalId, nationalId))
            return true;

        if (LoginIdentifierNormalizer.AreEquivalent(user.Username, nationalId))
            return true;

        return LoginIdentifierNormalizer.AreEquivalent(user.Mobile, nationalId);
    }

    public static User? FindByIdentifiers(IEnumerable<User> users, string? nationalId, string? mobile, int? excludeUserId = null)
    {
        foreach (var user in users)
        {
            if (excludeUserId is int id && user.Id == id)
                continue;

            if (MatchesAnyIdentifier(user, nationalId, mobile))
                return user;
        }

        return null;
    }
}
