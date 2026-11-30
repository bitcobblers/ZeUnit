namespace ZeUnit.Reporters;

public class TeamCityReporter : IZeReporter
{
    private readonly TextWriter output;

    public TeamCityReporter() : this(Console.Out)
    {
    }

    public TeamCityReporter(TextWriter output)
    {
        this.output = output;
    }

    public void OnNext((ZeTest, Fact) value)
    {
        var (test, result) = value;
        var name = Escape(string.IsNullOrEmpty(test.Name)
            ? $"{test.Class?.FullName}.{test.Method?.Name}"
            : test.Name);

        output.WriteLine($"##teamcity[testStarted name='{name}']");

        switch (result.State)
        {
            case ZeStatus.Skipped:
            case ZeStatus.Deferred:
                var skipReason = Escape(string.Join("; ", result.Select(a => a.Message)));
                output.WriteLine($"##teamcity[testIgnored name='{name}' message='{skipReason}']");
                break;

            case ZeStatus.Failed:
            case ZeStatus.Error:
                var messages = Escape(string.Join("; ", result.Where(a => a.Status is ZeStatus.Failed or ZeStatus.Error).Select(a => a.Message)));
                var details = Escape(string.Join(Environment.NewLine, result.Select(a => a.ToString())));
                output.WriteLine($"##teamcity[testFailed name='{name}' message='{messages}' details='{details}']");
                break;
        }

        var durationMs = (long)Math.Round(result.Duration.TotalMilliseconds);
        output.WriteLine($"##teamcity[testFinished name='{name}' duration='{durationMs}']");
    }

    public void OnError(Exception error)
    {
        var message = Escape(error.Message);
        var details = Escape(error.StackTrace ?? error.ToString());
        output.WriteLine($"##teamcity[message text='{message}' errorDetails='{details}' status='ERROR']");
    }

    public void OnCompleted()
    {
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value
            .Replace("|", "||")
            .Replace("'", "|'")
            .Replace("\n", "|n")
            .Replace("\r", "|r")
            .Replace("[", "|[")
            .Replace("]", "|]");
    }
}
