using System;
using System.Collections.Concurrent;
using System.Reflection;
using ZeUnit.Binders;
using ZeUnit.CodeView;

namespace ZeUnit;

public class ZeDependencyChainParser
{
    public string[] Parse(Type type, MethodInfo method)
    {
        var dependsOnAttributes = type.GetCustomAttributes()
                .Where(n => n.GetType().IsAssignableTo(typeof(DependsOnAttribute)))
                .Select(n => ((DependsOnAttribute)n).ClassType)
                .Where(t => t != null)
                .Select(t => t!);

        var dependsOnMethodAttributes = method.GetCustomAttributes()
            .Where(n => n.GetType().IsAssignableTo(typeof(DependsOnAttribute)))
            .Select(n => (DependsOnAttribute)n)
            .Select(n => (n.ClassType ?? type).FullName + ":" + n.Dependency);

        return type.GetInterfaces()
            .Where(n => n.IsGenericType && n.GetGenericTypeDefinition() == typeof(IDependsOn<>))
            .Select(n => n.GenericTypeArguments[0])
            .Concat(dependsOnAttributes)
            .Select(n => n.FullName!)
            .Concat(dependsOnMethodAttributes)
            .ToArray();
    }
}

public class ZeDiscovery : IEnumerable<ZeTest>
{
    private static readonly FileIndexParser Parser = new();
    private static readonly ConcurrentDictionary<string, Lazy<Dictionary<(string ClassName, string MethodName), MethodCodeInfo>>> CodeCache = new();

    private static MethodCodeInfo? ResolveCodeInfo(string directory, string className, string methodName)
    {
        var lazyMap = CodeCache.GetOrAdd(directory, static dir => new Lazy<Dictionary<(string ClassName, string MethodName), MethodCodeInfo>>(() =>
        {
            using var provider = new ZeCodeSolutionProvider(dir);
            return provider.Code()
                .SelectMany(n => Parser.ReadTest(n))
                .GroupBy(x => (x.ClassName, x.MethodName))
                .ToDictionary(g => g.Key, g => g.First());
        }, LazyThreadSafetyMode.ExecutionAndPublication));

        return lazyMap.Value.TryGetValue((className, methodName), out var info) ? info : null;
    }
   
    private readonly ZeDependencyChainParser _parser = new();
    private readonly List<ZeTest> tests = new();
    private readonly List<Type> supportedTypes = new();

    public ZeDiscovery(IEnumerable<Type> supportedTypes)
    {
        this.supportedTypes.AddRange(supportedTypes);
    }

    private readonly List<Func<Type, bool>> conditions = new()
    {
        (type) => type.Namespace != "ZeUnit",
    };
    public ZeDiscovery FromAssemblies(Assembly[] sources)
    {
        foreach (var assembly in sources)
        {
            this.FromAssembly(assembly);
        }

        return this;
    }

    public ZeDiscovery Where(Func<Type, bool> selector)
    {
        conditions.Add(selector);
        return this;
    }

    public ComposerMethodFactory MethodFactory = new();

    public ZeDiscovery FromAssembly(string source)
    {
        ; return this.FromAssembly(Assembly.LoadFile(source));
    }

    public ZeDiscovery FromAssembly(Assembly source)
    {
        var discoveryDir = Environment.CurrentDirectory;
        var errorClass = new DiscoveryErrorLifecycleFactory();
        var tracker = new IndexTracker();
        var factoriesByClass = new Dictionary<TypeInfo, IZeClassFactory>();

        foreach (var method in source
            .GetTypes()
            .SelectMany(type => (type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            .Where(m => supportedTypes.Contains(m.ReturnType))))
        {
            var classType = method.DeclaringType!.GetTypeInfo();
            var attributes = method.GetCustomAttributes()
                .ToArray();
            var skipAttr = attributes.OfType<SkipAttribute>().FirstOrDefault()
                ?? classType.GetCustomAttributes().OfType<SkipAttribute>().FirstOrDefault();

            try
            {
                if (!factoriesByClass.TryGetValue(classType, out var factory))
                {
                    var lifecycle = classType.GetInterfaces()
                        .Where(n => n.IsGenericType && n.GetGenericTypeDefinition() == typeof(IZeLifecycle<>))
                        .Select(n => n.GenericTypeArguments[0])
                        .FirstOrDefault();

                    factory = lifecycle != null
                        ? CreateLifecycleFactory(lifecycle, classType)
                        : new TransientLifecycleFactory(classType, new ComposerClassFactory(classType));

                    factoriesByClass[classType] = factory;
                }

                var dependsOn = _parser.Parse(classType, method);
                var composers = this.MethodFactory.Get(attributes).ToArray();
                var methodActivations = composers
                    .SelectMany(n => n.Get(method).Select(a => (n.GetType().Name, a)))
                    .ToArray();

                foreach (var composer in composers)
                {
                    composer.Dispose();
                }

                foreach (var activation in methodActivations)
                {
                    var index = tracker.IndexFor(classType.Name, method.Name);
                    var test = new ZeTest()
                    {
                        Name = $"{classType.Namespace}::{classType.Name}::{method.Name}-{activation.Name}.{activation.a.Key}.{index}",
                        Class = classType,
                        ClassFactory = factory,
                        Method = method,
                        Arguments = activation.a.ArgumentsFactory ?? (() => activation.a.Arguments),
                        DependsOn = dependsOn,
                        Skipped = skipAttr != null,
                        SkipReason = skipAttr?.Reason
                    };
                    test.SetCodeInfoFactory(() => ResolveCodeInfo(discoveryDir, classType.Name, method.Name));
                    tests.Add(test);
                }
            }
            catch (Exception ex)
            {
                var errorTest = new ZeTest()
                {
                    Name = $"{classType.Namespace}::{classType.Name}::{method.Name}-Discovery.Lifecycle",
                    Class = classType,
                    ClassFactory = errorClass,
                    Method = errorClass.GetHandler(),
                    Arguments = () => new object[] { ex },
                    DependsOn = Array.Empty<string>(),
                    Skipped = skipAttr != null,
                    SkipReason = skipAttr?.Reason
                };
                errorTest.SetCodeInfoFactory(() => ResolveCodeInfo(discoveryDir, classType.Name, method.Name));
                tests.Add(errorTest);
            }
        }

        return this;
    }

    private static IZeClassFactory CreateLifecycleFactory(Type lifecycle, TypeInfo classType)
    {
        var typeAndComposerCtor = lifecycle.GetConstructor([typeof(TypeInfo), typeof(ComposerClassFactory)]);
        if (typeAndComposerCtor != null)
        {
            return (IZeClassFactory)typeAndComposerCtor.Invoke([classType, new ComposerClassFactory(classType)]);
        }

        var typeOnlyCtor = lifecycle.GetConstructor([typeof(TypeInfo)]);
        if (typeOnlyCtor != null)
        {
            return (IZeClassFactory)typeOnlyCtor.Invoke([classType]);
        }

        var emptyCtor = lifecycle.GetConstructor(Type.EmptyTypes);
        if (emptyCtor != null)
        {
            return (IZeClassFactory)emptyCtor.Invoke(null);
        }

        throw new InvalidOperationException(
            $"Lifecycle factory '{lifecycle.FullName}' must define a constructor taking (TypeInfo, ComposerClassFactory), (TypeInfo), or no parameters.");
    }

    public IEnumerator<ZeTest> GetEnumerator() => tests
        .Where(test => conditions.Aggregate(true, (sum, n) => n(test.Class!) && sum))
        .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => this.GetEnumerator();
}

public class IndexTracker : Dictionary<string, int>
{
    public int IndexFor(string className, string methodName)
    {
        var key = $"{className}::{methodName}";
        if (!this.ContainsKey(key))
        {
            this[key] = 0;
        }

        return ++this[key];
    }
}
