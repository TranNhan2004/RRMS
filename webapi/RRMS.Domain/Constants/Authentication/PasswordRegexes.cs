using System.Text.RegularExpressions;

namespace RRMS.Domain.Constants.Authentication;

public static partial class PasswordRegexes
{
    [GeneratedRegex(@"\A[A-Za-z0-9!@#$%^&*()]{8,20}\z", RegexOptions.CultureInvariant)]
    public static partial Regex Password();
}
