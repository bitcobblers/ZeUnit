using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace ZeUnit.Assertions;

public static class StringAssertions
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<string?> ContainsText(this string? actual, string expected, StringComparison comparison = StringComparison.Ordinal) =>
        actual != null && actual.Contains(expected, comparison)
            ? new Fact<string?>(actual, isShared: false, passedCount: 1)
            : FailString(actual, $"String '{actual ?? "null"}' did not contain '{expected}'.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<string?> ContainsText(this Fact<string?> result, string expected, StringComparison comparison = StringComparison.Ordinal) =>
        result.Value != null && result.Value.Contains(expected, comparison)
            ? result.RecordPassTyped()
            : result.RecordFail(new AssertFailed($"String '{result.Value ?? "null"}' did not contain '{expected}'."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<string?> StartsWithText(this string? actual, string expected, StringComparison comparison = StringComparison.Ordinal) =>
        actual != null && actual.StartsWith(expected, comparison)
            ? new Fact<string?>(actual, isShared: false, passedCount: 1)
            : FailString(actual, $"String '{actual ?? "null"}' did not start with '{expected}'.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<string?> StartsWithText(this Fact<string?> result, string expected, StringComparison comparison = StringComparison.Ordinal) =>
        result.Value != null && result.Value.StartsWith(expected, comparison)
            ? result.RecordPassTyped()
            : result.RecordFail(new AssertFailed($"String '{result.Value ?? "null"}' did not start with '{expected}'."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<string?> EndsWithText(this string? actual, string expected, StringComparison comparison = StringComparison.Ordinal) =>
        actual != null && actual.EndsWith(expected, comparison)
            ? new Fact<string?>(actual, isShared: false, passedCount: 1)
            : FailString(actual, $"String '{actual ?? "null"}' did not end with '{expected}'.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<string?> EndsWithText(this Fact<string?> result, string expected, StringComparison comparison = StringComparison.Ordinal) =>
        result.Value != null && result.Value.EndsWith(expected, comparison)
            ? result.RecordPassTyped()
            : result.RecordFail(new AssertFailed($"String '{result.Value ?? "null"}' did not end with '{expected}'."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<string?> MatchesRegex(this string? actual, string pattern) =>
        actual != null && Regex.IsMatch(actual, pattern)
            ? new Fact<string?>(actual, isShared: false, passedCount: 1)
            : FailString(actual, $"String '{actual ?? "null"}' did not match pattern '{pattern}'.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<string?> MatchesRegex(this Fact<string?> result, string pattern) =>
        result.Value != null && Regex.IsMatch(result.Value, pattern)
            ? result.RecordPassTyped()
            : result.RecordFail(new AssertFailed($"String '{result.Value ?? "null"}' did not match pattern '{pattern}'."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<string?> IsEmptyOrNull(this string? actual) =>
        string.IsNullOrEmpty(actual)
            ? (actual is null ? Fact<string?>.PassedNull : new Fact<string?>(actual, isShared: false, passedCount: 1))
            : FailString(actual, $"String '{actual}' was expected to be null or empty.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<string?> IsEmptyOrNull(this Fact<string?> result) =>
        string.IsNullOrEmpty(result.Value)
            ? result.RecordPassTyped()
            : result.RecordFail(new AssertFailed($"String '{result.Value}' was expected to be null or empty."));

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<string?> IsWhiteSpaceOrNull(this string? actual) =>
        string.IsNullOrWhiteSpace(actual)
            ? (actual is null ? Fact<string?>.PassedNull : new Fact<string?>(actual, isShared: false, passedCount: 1))
            : FailString(actual, $"String '{actual}' was expected to be null or whitespace.");

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact<string?> IsWhiteSpaceOrNull(this Fact<string?> result) =>
        string.IsNullOrWhiteSpace(result.Value)
            ? result.RecordPassTyped()
            : result.RecordFail(new AssertFailed($"String '{result.Value}' was expected to be null or whitespace."));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact<string?> FailString(string? actual, string message) =>
        (Fact<string?>)new Fact<string?>(actual).Assert(new AssertFailed(message));
}
