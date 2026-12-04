using System.Reflection;
using System.Text.Json;

namespace Vision.Tests;

internal static class Program
{
    /// <summary>顺序运行独立检查，每项创建新实例并清理资源，任一失败均返回 1。</summary>
    private static async Task<int> Main(string[] args)
    {
        int failed = 0;
        List<object> report = new();
        foreach (Type type in Assembly.GetExecutingAssembly().GetTypes().OrderBy(type => type.Name))
        {
            foreach (MethodInfo method in type.GetMethods().Where(method => method.IsDefined(typeof(TestCaseAttribute))).OrderBy(method => method.Name))
            {
                TestCaseAttribute test = method.GetCustomAttribute<TestCaseAttribute>()!;
                if (test.Network && Environment.GetEnvironmentVariable("VISION_TEST_NETWORK") != "1")
                    continue;
                if (test.SampleDirectory
                    && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("VISION_TEST_CIRCLIP_DIR")))
                    continue;
                object? instance = null;
                Exception? error = null;
                string name = type.Name + "." + method.Name;
                try
                {
                    instance = Activator.CreateInstance(type);
                    object? outcome = method.Invoke(instance, null);
                    if (outcome is Task task) await task;
                }
                catch (Exception exception)
                {
                    error = exception is TargetInvocationException invocation ? invocation.InnerException ?? invocation : exception;
                }
                finally
                {
                    try { (instance as IDisposable)?.Dispose(); }
                    catch (Exception cleanupException) { error ??= cleanupException; }
                }
                if (error != null) failed++;
                Console.WriteLine($"{(error == null ? "PASS" : "FAIL")} {name}");
                if (error != null) Console.WriteLine(error);
                report.Add(new { Name = name, Passed = error == null, Error = error?.ToString() });
            }
        }
        Console.WriteLine($"检查总数：{report.Count}，通过：{report.Count - failed}，失败：{failed}");
        if (args.Length == 1)
        {
            string path = Path.GetFullPath(args[0]);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        }
        return failed == 0 && report.Count > 0 ? 0 : 1;
    }
}
