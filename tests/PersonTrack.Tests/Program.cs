using System.Reflection;
using System.Text.Json;

namespace PersonTrack.Tests;

internal static class Program
{
    /// <summary>顺序运行全部带 TestCase 的检查，任一失败返回 1；可选参数为 JSON 报告路径。</summary>
    private static async Task<int> Main(string[] args)
    {
        int failed = 0;
        List<object> report = new();
        foreach (Type type in Assembly.GetExecutingAssembly().GetTypes().OrderBy(type => type.Name))
        {
            foreach (MethodInfo method in type.GetMethods()
                .Where(method => method.IsDefined(typeof(TestCaseAttribute))).OrderBy(method => method.Name))
            {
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
                    catch (Exception cleanup_exception) { error ??= cleanup_exception; }
                }
                if (error != null) failed++;
                Console.WriteLine((error == null ? "PASS " : "FAIL ") + name);
                if (error != null) Console.WriteLine(error);
                report.Add(new { Name = name, Passed = error == null, Error = error?.ToString() });
            }
        }
        Console.WriteLine("检查总数：" + report.Count + "，通过：" + (report.Count - failed) + "，失败：" + failed);
        if (args.Length == 1)
        {
            string path = Path.GetFullPath(args[0]);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        }
        return failed == 0 && report.Count > 0 ? 0 : 1;
    }
}

