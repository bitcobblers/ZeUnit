using System.Reflection;
using ZeUnit.Assertions;
using ZeUnit.Composers;

namespace ZeUnit.Tests;

public class TransientLifecycleFactoryTests
{
    private sealed class ValueComposer(ZeComposerAttribute attribute) : IZeClassComposer
    {
        private readonly ValueComposerAttribute attr = (ValueComposerAttribute)attribute;

        public object? Get(Type args) => args.IsInstanceOfType(attr.Value) ? attr.Value : null;
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    private sealed class ValueComposerAttribute(object value) : ZeComposerAttribute<ValueComposer>
    {
        public object Value { get; } = value;
    }

    [ValueComposer("hello-zeunit")]
    private sealed class SingleStringConstructorTarget(string value)
    {
        public string Value { get; } = value;
    }

    [ValueComposer(new[] { 1, 2, 3 })]
    private sealed class SingleEnumerableConstructorTarget(IEnumerable<int> numbers)
    {
        public int[] Numbers { get; } = numbers.ToArray();
    }

    public Fact DoesNotWrapSingleStringConstructorParameterAsObjectArray()
    {
        var typeInfo = typeof(SingleStringConstructorTarget).GetTypeInfo();
        var factory = new TransientLifecycleFactory(typeInfo, new ComposerClassFactory(typeInfo));

        var instance = (SingleStringConstructorTarget)factory.Get();
        return instance.Value.Is("hello-zeunit");
    }

    public Fact InvokesSingleEnumerableConstructorParameterCleanly()
    {
        var typeInfo = typeof(SingleEnumerableConstructorTarget).GetTypeInfo();
        var factory = new TransientLifecycleFactory(typeInfo, new ComposerClassFactory(typeInfo));

        var instance = (SingleEnumerableConstructorTarget)factory.Get();
        return instance.Numbers.SequenceEqual([1, 2, 3]).True();
    }
}
