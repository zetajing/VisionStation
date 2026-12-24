namespace PersonTrack.Tests;

/// <summary>标识可直接运行的离线检查，不依赖额外测试平台。</summary>
[AttributeUsage(AttributeTargets.Method)]
internal sealed class TestCaseAttribute : Attribute
{
}

/// <summary>少量明确的断言；检查失败抛出异常，由入口统一记录并返回非零退出码。</summary>
internal static class Check
{
    public static void Equal<T>(T expected, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
            throw new InvalidOperationException("预期：" + expected + "；实际：" + actual);
    }

    public static void True(bool condition)
    {
        if (!condition) throw new InvalidOperationException("预期条件为真。");
    }

    public static void False(bool condition)
    {
        if (condition) throw new InvalidOperationException("预期条件为假。");
    }

    public static void Null(object? value)
    {
        if (value != null) throw new InvalidOperationException("预期为 null。");
    }

    public static void NotNull(object? value)
    {
        if (value == null) throw new InvalidOperationException("预期为非 null。");
    }

    public static T Single<T>(IEnumerable<T> values)
    {
        T[] items = values.ToArray();
        Equal(1, items.Length);
        return items[0];
    }

    public static void Empty<T>(IEnumerable<T> values)
    {
        if (values.Any()) throw new InvalidOperationException("预期集合为空。");
    }

    public static void Near(double expected, double actual, double tolerance = 1e-3)
    {
        if (Math.Abs(expected - actual) > tolerance)
            throw new InvalidOperationException("预期：" + expected + "；实际：" + actual + "；容差：" + tolerance);
    }

    public static T Throws<T>(Action action) where T : Exception
    {
        try { action(); }
        catch (T exception) { return exception; }
        throw new InvalidOperationException("预期抛出异常：" + typeof(T).Name);
    }
}

