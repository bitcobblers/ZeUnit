using System.Reactive.Linq;
using System.Reactive.Subjects;

namespace ZeUnit;

public class ZeRunner
{
    private readonly IEnumerable<ZeTestRunner> runners;    

    public ZeRunner(IEnumerable<ZeTestRunner> testRunners)
    {
        this.runners = testRunners;
    }

    public IObservable<(ZeTest, Fact)> Run(ZeTest test, IZeClassFactory factory)
    {
        if (test.Skipped)
        {
            var skipped = new Fact()
                .Assert(new AssertSkipped(test.SkipReason ?? "Skipped with Attribute"));
            return Observable.Return((test, skipped));
        }

        var startTime = DateTime.Now;
        try
        {                
            var runner = runners.First(n => n.SupportType == test.Method!.ReturnType);            
            return runner.Run(test, factory, test.Arguments?.Invoke() ?? Array.Empty<object>()).Select(n =>
            {
                n.Item2.Duration = DateTime.Now - startTime;
                return n;
            });
        }
        catch (Exception ex)
        {                
            return new ZeTestException(test, ex).Select(n =>
            {
                n.Item2.Duration = DateTime.Now - startTime;
                return n;
            });
        }
    }
}

public class ZeTestException : IObservable<(ZeTest, Fact)>
{
    private readonly ZeTest test;
    private readonly Exception ex;

    public ZeTestException(ZeTest test, Exception ex)
    {
        this.test = test;
        this.ex = ex;
    }

    public IDisposable Subscribe(IObserver<(ZeTest, Fact)> observer)
    {
        var errorResult = new Fact<Exception>(ex)
                    .Assert(new AssertError(ex));
        var errorSubject = new AsyncSubject<(ZeTest, Fact)>();
        errorSubject.OnNext((test, errorResult));
        errorSubject.OnCompleted();
        return errorSubject.Subscribe(observer);
    }
}
