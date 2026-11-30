using System;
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
    private static FileIndexParser parser = new();
    private readonly MethodCodeInfo[] codeProvider = new ZeCodeSolutionProvider().Code()
        .SelectMany(n=> parser.ReadTest(n))
        .ToArray();
   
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
        var errorClass = new DiscoveryErrorLifecycleFactory();
        foreach (var method in source
            .GetTypes()
            .SelectMany(type => (type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            .Where(m => supportedTypes.Contains(m.ReturnType))))
        {
            
            var tracker = new IndexTracker(); // TODO: need to do away with this.
            var classType = method.DeclaringType!.GetTypeInfo();
            var attributes = method.GetCustomAttributes()
                .ToArray();

            var codeInfo = codeProvider
                        .FirstOrDefault(x => x.MethodName == method.Name && x.ClassName == classType.Name);
            try
            {
                var lifecycle = classType.GetInterfaces()
                    .Where(n => n.IsGenericType && n.GetGenericTypeDefinition() == typeof(IZeLifecycle<>))
                    .Select(n => n.GenericTypeArguments[0])
                    .FirstOrDefault();

                var factory = lifecycle != null
                    ? CreateLifecycleFactory(lifecycle, classType)
                    : new TransientLifecycleFactory(classType, new ComposerClassFactory(classType));

                var dependsOn = _parser.Parse(classType, method);
                var composers = this.MethodFactory.Get(attributes);

                var methodActivations = composers.SelectMany(n => n.Get(method).Select(a => (n.GetType().Name, a)));
                foreach (var activation in methodActivations)
                {
                    var index = tracker.IndexFor(classType.Name, method.Name);
                    tests.Add(new ZeTest()
                    {
                        Name = $"{classType.Namespace}::{classType.Name}::{method.Name}-{activation.Name}.{activation.a.Key}.{index}",
                        Class = classType,
                        CodeInfo = codeInfo,
                        ClassFactory = factory,
                        Method = method,
                        Arguments = () => activation.a.Arguments,
                        DependsOn = dependsOn,
                        Skipped = attributes.Any(n => n is SkipAttribute)
                    });
                }
            }
            catch (Exception ex)
            {
                tests.Add(new ZeTest()
                {
                    Name = $"{classType.Namespace}::{classType.Name}::{method.Name}-Discovery.Lifecycle",
                    Class = classType,
                    ClassFactory = errorClass,
                    CodeInfo = codeInfo,
                    Method = errorClass.GetHandler(),
                    Arguments = () => new object[] { ex },
                    DependsOn = Array.Empty<string>(),
                    Skipped = attributes.Any(n => n is SkipAttribute)
                });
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
