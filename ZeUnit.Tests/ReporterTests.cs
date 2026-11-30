using System.Reflection;
using ZeUnit.Assertions;
using ZeUnit.Reporters;
using ZeUnit.Story;

namespace ZeUnit.Tests;

public class ReporterTests
{
    private sealed class DummySuite
    {
        internal void SampleMethod() { }
    }

    public Fact StoryReporterRendersMessagesStatusesAndErrorsWithoutThrowing()
    {
        var htmlPath = Path.Combine(Path.GetTempPath(), $"zeunit-story-{Guid.NewGuid():N}.html");
        try
        {
            var method = typeof(DummySuite).GetMethod(nameof(DummySuite.SampleMethod), BindingFlags.Instance | BindingFlags.NonPublic)!;
            var test = new ZeTest
            {
                Name = "DummySuite::SampleMethod",
                Class = typeof(DummySuite).GetTypeInfo(),
                Method = method
            };

            var reporter = new StoryReporter(htmlPath);
            reporter.OnNext((test, (Fact)(true, "passed-message-text")));
            reporter.OnNext((test, Is.Skipped("skipped-message-text")));
            reporter.OnError(new InvalidOperationException("stream-error-text"));

            var html = File.ReadAllText(htmlPath);
            var ok = html.Contains("passed-message-text", StringComparison.Ordinal)
                && html.Contains("skipped-message-text", StringComparison.Ordinal)
                && html.Contains("alert-warning", StringComparison.Ordinal)
                && html.Contains("stream-error-text", StringComparison.Ordinal);

            return (ok, "StoryReporter HTML missing expected message, warning class, or error section.");
        }
        finally
        {
            if (File.Exists(htmlPath))
            {
                File.Delete(htmlPath);
            }
        }
    }

    public Fact TeamCityReporterEmitsEscapedServiceMessages()
    {
        using var writer = new StringWriter();
        var reporter = new TeamCityReporter(writer);

        var method = typeof(DummySuite).GetMethod(nameof(DummySuite.SampleMethod), BindingFlags.Instance | BindingFlags.NonPublic)!;
        var test = new ZeTest
        {
            Name = "Suite::Test[1]",
            Class = typeof(DummySuite).GetTypeInfo(),
            Method = method
        };

        var failedFact = (Fact)(false, "bad 'quote' [bracket]\nline2");
        failedFact.Duration = TimeSpan.FromMilliseconds(12);

        reporter.OnNext((test, failedFact));
        reporter.OnNext((test, Is.Skipped("skip|reason")));
        reporter.OnError(new InvalidOperationException("fatal"));
        reporter.OnCompleted();

        var text = writer.ToString();
        var ok = text.Contains("##teamcity[testStarted name='Suite::Test|[1|]']", StringComparison.Ordinal)
            && text.Contains("##teamcity[testFailed name='Suite::Test|[1|]' message='bad |'quote|' |[bracket|]|nline2'", StringComparison.Ordinal)
            && text.Contains("##teamcity[testFinished name='Suite::Test|[1|]' duration='12']", StringComparison.Ordinal)
            && text.Contains("##teamcity[testIgnored name='Suite::Test|[1|]' message='skip||reason']", StringComparison.Ordinal)
            && text.Contains("##teamcity[message text='fatal'", StringComparison.Ordinal)
            && text.Contains("status='ERROR']", StringComparison.Ordinal);

        return (ok, $"Unexpected TeamCity output:\n{text}");
    }
}
