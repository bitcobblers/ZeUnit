using System.Text.RegularExpressions;

namespace ZeUnit.Assertions;

public static class StringAssertions
{
    public static Fact<string?> ContainsText(this string? actual, string expected, StringComparison comparison = StringComparison.Ordinal)
        => new Fact<string?>(actual).ContainsText(expected, comparison);

    public static Fact<string?> ContainsText(this Fact<string?> result, string expected, StringComparison comparison = StringComparison.Ordinal)
    {
        var ok = result.Value != null && result.Value.Contains(expected, comparison);
        return (Fact<string?>)result.Assert(ok
            ? new AssertPassed($"String contains '{expected}'.")
            : new AssertFailed($"String '{result.Value ?? "null"}' did not contain '{expected}'."));
    }

    public static Fact<string?> StartsWithText(this string? actual, string expected, StringComparison comparison = StringComparison.Ordinal)
        => new Fact<string?>(actual).StartsWithText(expected, comparison);

    public static Fact<string?> StartsWithText(this Fact<string?> result, string expected, StringComparison comparison = StringComparison.Ordinal)
    {
        var ok = result.Value != null && result.Value.StartsWith(expected, comparison);
        return (Fact<string?>)result.Assert(ok
            ? new AssertPassed($"String starts with '{expected}'.")
            : new AssertFailed($"String '{result.Value ?? "null"}' did not start with '{expected}'."));
    }

    public static Fact<string?> EndsWithText(this string? actual, string expected, StringComparison comparison = StringComparison.Ordinal)
        => new Fact<string?>(actual).EndsWithText(expected, comparison);

    public static Fact<string?> EndsWithText(this Fact<string?> result, string expected, StringComparison comparison = StringComparison.Ordinal)
    {
        var ok = result.Value != null && result.Value.EndsWith(expected, comparison);
        return (Fact<string?>)result.Assert(ok
            ? new AssertPassed($"String ends with '{expected}'.")
            : new AssertFailed($"String '{result.Value ?? "null"}' did not end with '{expected}'."));
    }

    public static Fact<string?> MatchesRegex(this string? actual, string pattern)
        => new Fact<string?>(actual).MatchesRegex(pattern);

    public static Fact<string?> MatchesRegex(this Fact<string?> result, string pattern)
    {
        var ok = result.Value != null && Regex.IsMatch(result.Value, pattern);
        return (Fact<string?>)result.Assert(ok
            ? new AssertPassed($"String matched pattern '{pattern}'.")
            : new AssertFailed($"String '{result.Value ?? "null"}' did not match pattern '{pattern}'."));
    }

    public static Fact<string?> IsEmptyOrNull(this string? actual)
        => new Fact<string?>(actual).IsEmptyOrNull();

    public static Fact<string?> IsEmptyOrNull(this Fact<string?> result)
    {
        var ok = string.IsNullOrEmpty(result.Value);
        return (Fact<string?>)result.Assert(ok
            ? new AssertPassed("String is null or empty as expected.")
            : new AssertFailed($"String '{result.Value}' was expected to be null or empty."));
    }

    public static Fact<string?> IsWhiteSpaceOrNull(this string? actual)
        => new Fact<string?>(actual).IsWhiteSpaceOrNull();

    public static Fact<string?> IsWhiteSpaceOrNull(this Fact<string?> result)
    {
        var ok = string.IsNullOrWhiteSpace(result.Value);
        return (Fact<string?>)result.Assert(ok
            ? new AssertPassed("String is null or whitespace as expected.")
            : new AssertFailed($"String '{result.Value}' was expected to be null or whitespace."));
    }
}
