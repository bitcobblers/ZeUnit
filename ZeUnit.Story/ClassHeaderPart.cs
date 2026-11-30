namespace ZeUnit.Story;

public class ClassHeaderPart : HandlebarsPart
{
    public ClassHeaderPart()
    {
        this.Compile(new StringSource(@"<h2>{{name}}</h2>"));
    }
}
