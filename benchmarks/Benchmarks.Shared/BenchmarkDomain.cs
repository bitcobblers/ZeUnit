using System.Collections.Concurrent;
using Autofac;
using Lamar;

namespace Benchmarks.Shared;

public interface ICalculatorOperation
{
    double? Apply(double? current, double[] args);
}

public class AddOperation : ICalculatorOperation
{
    public double? Apply(double? current, double[] args)
    {
        if (args is null || args.Length == 0)
        {
            return current ?? 0d;
        }

        var sum = current ?? 0d;
        foreach (var value in args)
        {
            sum += value;
        }

        return sum;
    }
}

public class SubtractOperation : ICalculatorOperation
{
    public double? Apply(double? current, double[] args)
    {
        if (args is null || args.Length == 0)
        {
            return current ?? 0d;
        }

        var result = current ?? 0d;
        foreach (var value in args)
        {
            result -= value;
        }

        return result;
    }
}

public interface ICalculator
{
    ICalculator Register(ICalculatorOperation operation);
    ICalculator Apply<TOperation>(params double[] args) where TOperation : ICalculatorOperation;
    ICalculator Apply(Type operation, params double[] args);
    double? Value { get; }
}

public class Calculator : ICalculator
{
    private readonly Dictionary<Type, ICalculatorOperation> _operations = new();

    public double? Value { get; private set; } = 0d;

    public ICalculator Register(ICalculatorOperation operation)
    {
        _operations[operation.GetType()] = operation;
        return this;
    }

    public ICalculator Apply<TOperation>(params double[] args) where TOperation : ICalculatorOperation =>
        Apply(typeof(TOperation), args);

    public ICalculator Apply(Type operationType, params double[] args)
    {
        Value = _operations.TryGetValue(operationType, out var operation)
            ? operation.Apply(Value, args)
            : null;
        return this;
    }
}

public class CalculatorRegistry : ServiceRegistry
{
    public CalculatorRegistry()
    {
        For<ICalculator>().Use(_ => new Calculator()
            .Register(new AddOperation())
            .Register(new SubtractOperation()));
        For<ISimpleInjectedDependency>().Use<DefaultDependency>();
        For<ISimpleInjectedService>().Use<SimpleInjectedService>();
    }
}

public interface ISimpleInjectedDependency
{
    string Value();
}

public class DefaultDependency : ISimpleInjectedDependency
{
    public string Value() => "Lamar";
}

public interface ISimpleInjectedService
{
    string Test();
}

public class SimpleInjectedService(ISimpleInjectedDependency dependency) : ISimpleInjectedService
{
    public string Test() => dependency.Value();
}

public class SimpleServiceInjectionModule : Module
{
    protected override void Load(ContainerBuilder builder)
    {
        builder.RegisterType<SimpleInjectedService>().As<ISimpleInjectedService>();
    }
}

public class SimpleServiceInjectionRegistry : ServiceRegistry
{
    public SimpleServiceInjectionRegistry()
    {
        For<ISimpleInjectedDependency>().Use<DefaultDependency>();
        For<ISimpleInjectedService>().Use<SimpleInjectedService>();
    }
}

public interface IFakeService
{
    int GetOne();
    int Add(int value);
}

public class SystemUnderTest(IFakeService service)
{
    public int DoWork() => service.GetOne();
    public int DoWorkAdd(int value) => service.GetOne() + value;
}

public class SomePocoType
{
    public string Text { get; set; } = string.Empty;
}

public class SharedCounter
{
    public int Count;
    public int Increment() => Interlocked.Increment(ref Count);
    public void Reset() => Interlocked.Exchange(ref Count, 0);
}

public static class FileTestDataHelper
{
    private static readonly ConcurrentDictionary<string, string[]> CachedFileLists = new();

    public static string ResolvePath(string relativePath)
    {
        var full = Path.GetFullPath(relativePath);
        if (File.Exists(full) || Directory.Exists(full))
        {
            return full;
        }

        return Path.Combine(AppContext.BaseDirectory, relativePath);
    }

    public static IEnumerable<string> GetFiles(string relativeDir, string? extensionFilter = null)
    {
        var dir = ResolvePath(relativeDir);
        var key = $"{dir}|{extensionFilter ?? "*"}";
        return CachedFileLists.GetOrAdd(key, _ =>
        {
            var files = Directory.GetFiles(dir);
            if (!string.IsNullOrEmpty(extensionFilter))
            {
                files = files.Where(f => f.EndsWith(extensionFilter, StringComparison.OrdinalIgnoreCase)).ToArray();
            }

            Array.Sort(files, StringComparer.Ordinal);
            return files;
        });
    }

    public static IEnumerable<(string TestFile, string ResultFile)> GetFilePairs(string relativeDir)
    {
        var dir = ResolvePath(relativeDir);
        var testFiles = Directory.GetFiles(dir, "*.test.txt").OrderBy(f => f, StringComparer.Ordinal).ToArray();
        foreach (var testFile in testFiles)
        {
            var prefix = Path.GetFileName(testFile).Split('.')[0];
            var resultFile = Path.Combine(dir, $"{prefix}.result.txt");
            if (File.Exists(resultFile))
            {
                yield return (testFile, resultFile);
            }
        }
    }
}
