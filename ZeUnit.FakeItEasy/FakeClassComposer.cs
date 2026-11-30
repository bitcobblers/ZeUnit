using ZeUnit.Composers;

namespace ZeUnit.FakeItEasy;

public class FakeClassComposer<TAttribute> : ZeClassComposer<TAttribute>
    where TAttribute : ZeComposerAttribute, IZeBuilderAttribute
{
    private readonly Dictionary<Type, object> fakes = new();

    public FakeClassComposer(ZeComposerAttribute[] attributes)
        : base(attributes)
    {
        foreach (var attr in this.Attributes)
        {
            fakes[attr.Type] = attr.Build();
        }
    }

    public override object? Get(Type args)
        => fakes.TryGetValue(args, out var value) ? value : default;
}
