using System.Reactive.Subjects;

namespace ZeUnit.TestRunners;

public class EnumerableTestRunner : ZeTestRunner<IEnumerable<Fact>>
{
    public override IObservable<(ZeTest, Fact)> Run(ZeTest test, IZeClassFactory factory, object[] arguments)
    {
        var subject = new ReplaySubject<(ZeTest, Fact)>();
        try
        {
            var instance = factory.Get();
            foreach (var result in (IEnumerable<Fact>)test.Method!.Invoke(instance, arguments.Length > 0 ? arguments : null)!)
            {
                subject.OnNext((test, result));
            }
        }
        catch (Exception ex)
        {
            subject.OnNext((test, new Fact<Exception>(ex).Assert(new AssertError(ex))));
        }

        subject.OnCompleted();
        return subject;
    }
}
