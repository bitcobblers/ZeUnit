using System.Reflection;
using ZeUnit.Assertions;
using ZeUnit.Composers;

namespace ZeUnit.Tests;

public class ComposerClassFactoryTests
{
    private sealed class SingleBaseAttributeComposer(ZeComposerAttribute attribute) : IZeClassComposer
    {
        public object? Get(Type args) => args == typeof(string)
            ? $"resolved:{((SingleBaseComposerAttribute)attribute).Tag}"
            : null;
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    private sealed class SingleBaseComposerAttribute(string tag) : ZeComposerAttribute<SingleBaseAttributeComposer>
    {
        public string Tag { get; } = tag;
    }

    private sealed class SingleDerivedAttributeComposer(SingleDerivedComposerAttribute attribute) : IZeClassComposer
    {
        public object? Get(Type args) => args == typeof(int) ? attribute.Value : null;
    }

    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    private sealed class SingleDerivedComposerAttribute(int value) : ZeComposerAttribute<SingleDerivedAttributeComposer>
    {
        public int Value { get; } = value;
    }

    [SingleBaseComposer("alpha")]
    [SingleDerivedComposer(42)]
    private sealed class SampleTarget(string text, int number)
    {
        public string Text { get; } = text;
        public int Number { get; } = number;
    }

    public Fact ResolvesSingleBaseZeComposerAttributeConstructor()
    {
        var factory = new ComposerClassFactory(typeof(SampleTarget));
        var ctor = typeof(SampleTarget).GetConstructors().Single();
        var param = ctor.GetParameters()[0];

        return factory.Get(param).IsType<string>().Is("resolved:alpha");
    }

    public Fact ResolvesSingleDerivedZeComposerAttributeConstructor()
    {
        var factory = new ComposerClassFactory(typeof(SampleTarget));
        var ctor = typeof(SampleTarget).GetConstructors().Single();
        var param = ctor.GetParameters()[1];

        return factory.Get(param).IsType<int>().Is(42);
    }
}
