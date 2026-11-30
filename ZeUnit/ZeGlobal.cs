namespace ZeUnit;

using System.Reactive.Linq;

public static class ZeGlobal
{        
    public static IObservable<(ZeTest, Fact)> Unit(ZeBuilder builder)   
    {
        var reporter = builder.GetReporter();
        return ZeDependencyScheduler
            .Run(builder.GetDiscovery(), builder.Runners())
            .Do(reporter);
    }
}