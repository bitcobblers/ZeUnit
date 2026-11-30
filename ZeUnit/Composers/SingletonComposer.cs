namespace ZeUnit.Composers;



public class SingletonComposer<TAttribute> : ZeClassComposer<TAttribute>
    where TAttribute : ZeComposerAttribute, IZeBuilderAttribute
{
    public SingletonComposer(ZeComposerAttribute[] attributes)
       : base(attributes)
    {
        foreach (var attr in this.Attributes)
        {
            ZeSingletonContainer.State.GetOrAdd(attr.Type, _ => attr.Build());
        }
    }

    public override object? Get(Type args)
       => ZeSingletonContainer.State.TryGetValue(args, out var value)
           ? value
           : default;
}
