using System.Runtime.CompilerServices;

namespace ZeUnit.Assertions;

public static class Is
{
    public static Fact Skipped(string message = "Skipped during execution.") => new Fact().Assert(new AssertSkipped(message));
}

public static class Is<TException>
    where TException : Exception
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact Thrown<TArg, TType>(Func<TArg, TType> fn, TArg arg)
    {
        return Thrown(() => { _ = fn(arg); });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact Thrown<TArg1, TArg2, TType>(Func<TArg1, TArg2, TType> fn, TArg1 arg1, TArg2 arg2)
    {
        return Thrown(() => { _ = fn(arg1, arg2); });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact Thrown<TArg1, TArg2, TArg3, TType>(Func<TArg1, TArg2, TArg3, TType> fn, TArg1 arg1, TArg2 arg2, TArg3 arg3)
    {
        return Thrown(() => { _ = fn(arg1, arg2, arg3); });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact Thrown<TArg1, TArg2, TArg3, TArg4, TType>(Func<TArg1, TArg2, TArg3, TArg4, TType> fn, TArg1 arg1, TArg2 arg2, TArg3 arg3, TArg4 arg4)
    {
        return Thrown(() => { _ = fn(arg1, arg2, arg3, arg4); });
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Fact Thrown<TType>(Func<TType> fn)
    {
        return Thrown(() => { _ = fn(); });
    }

    public static Fact Thrown(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            return EvaluateException(ex);
        }

        return FailNoException();
    }

    public static Task<Fact> ThrownAsync<TResult>(Func<Task<TResult>> action)
        => ThrownAsync(async () => { _ = await action(); });

    public static async Task<Fact> ThrownAsync(Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            return EvaluateException(ex);
        }

        return FailNoException();
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Fact EvaluateException(Exception ex)
    {
        if (ex is TException)
        {
            return Fact.Passed;
        }

        return FailWrongException(ex);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact FailWrongException(Exception ex) =>
        new Fact()
            .Assert(new AssertFailed($"Expected {typeof(TException)} but error of type {ex.GetType()} was thrown."))
            .Assert(new AssertError(ex));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Fact FailNoException() =>
        new Fact().Assert(new AssertFailed($"Expected {typeof(TException)} but no error was thrown."));
}
