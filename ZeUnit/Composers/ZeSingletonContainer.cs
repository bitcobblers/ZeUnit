using System.Collections.Concurrent;

namespace ZeUnit.Composers;

public static class ZeSingletonContainer
{
    public static ConcurrentDictionary<Type, object> State { get; } = new();

    public static void Reset() => State.Clear();
}
