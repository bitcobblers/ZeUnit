using System.Reflection;
using ZeUnit.Assertions;

namespace ZeUnit.Tests;

public class DiscoveryLifecycleTests
{
    private sealed class MarkerDependency { }

    private sealed class CustomParameterlessLifecycle : IZeClassFactory
    {
        public object Get() => new ParameterlessLifecycleTarget();
        public void Dispose() { }
    }

    private sealed class CustomTypeInfoLifecycle(TypeInfo typeInfo) : IZeClassFactory
    {
        public object Get() => Activator.CreateInstance(typeInfo)!;
        public void Dispose() { }
    }

    private sealed class ParameterlessLifecycleTarget : IZeLifecycle<CustomParameterlessLifecycle>
    {
        internal Fact Check() => true;
    }

    private sealed class TypeInfoLifecycleTarget : IZeLifecycle<CustomTypeInfoLifecycle>
    {
        internal Fact Check() => true;
    }

    private sealed class TransientSuiteTarget : TransientSuite
    {
        internal Fact Check() => true;
    }

    [DependsOn(typeof(ParameterlessLifecycleTarget))]
    private sealed class DependsOnTarget : IDependsOn<MarkerDependency>
    {
        [DependsOn("FirstStep")]
        internal void SecondStep() { }
    }

    public Fact DiscoversTransientSuiteViaOpenGenericIZeLifecycle()
    {
        var iface = typeof(TransientSuiteTarget).GetInterfaces()
            .FirstOrDefault(n => n.IsGenericType && n.GetGenericTypeDefinition() == typeof(IZeLifecycle<>));

        return iface.IsNotNull();
    }

    public Fact InstantiatesParameterlessTypeInfoAndTransientLifecycleFactories()
    {
        var discoveryType = typeof(ZeDiscovery);
        var helper = discoveryType.GetMethod("CreateLifecycleFactory", BindingFlags.Static | BindingFlags.NonPublic)!;

        var f1 = helper.Invoke(null, [typeof(CustomParameterlessLifecycle), typeof(ParameterlessLifecycleTarget).GetTypeInfo()]);
        var f2 = helper.Invoke(null, [typeof(CustomTypeInfoLifecycle), typeof(TypeInfoLifecycleTarget).GetTypeInfo()]);
        var f3 = helper.Invoke(null, [typeof(TransientLifecycleFactory), typeof(TransientSuiteTarget).GetTypeInfo()]);

        return (f1 is CustomParameterlessLifecycle && f2 is CustomTypeInfoLifecycle && f3 is TransientLifecycleFactory,
            "All three lifecycle factory constructor patterns should instantiate cleanly.");
    }

    public Fact ParsesIDependsOnAndMethodOnlyDependsOnWithoutNullReference()
    {
        var parser = new ZeDependencyChainParser();
        var method = typeof(DependsOnTarget).GetMethod(
            nameof(DependsOnTarget.SecondStep),
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        var deps = parser.Parse(typeof(DependsOnTarget), method);

        var hasInterfaceDep = deps.Contains(typeof(MarkerDependency).FullName);
        var hasClassAttrDep = deps.Contains(typeof(ParameterlessLifecycleTarget).FullName);
        var hasMethodAttrDep = deps.Contains($"{typeof(DependsOnTarget).FullName}:FirstStep");

        return (hasInterfaceDep && hasClassAttrDep && hasMethodAttrDep,
            $"Parsed dependencies: {string.Join("; ", deps)}");
    }
}
