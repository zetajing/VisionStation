using PersonTrack.Desktop.Diagnostics;
using PersonTrack.Desktop.Forms;
using PersonTrack.Infrastructure.Storage;

namespace PersonTrack.Desktop;

internal static class Program
{
    /// <summary>STA 入口。启动失败显示原因；不自动连接任何设备或 AI 服务。</summary>
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try
        {
            PersonTrackPaths paths = PersonTrackPaths.CreateDefault();
            using ApplicationServices services = new(paths);
            services.InitializeAsync().GetAwaiter().GetResult();
            if (args.Length == 3 && args[0] == "--analyze-check")
            {
                // 真实录像实测：与界面“开始分析”同一管线，输出截图与报告后退出。
                Environment.ExitCode = Diagnostics.AnalyzeCheck.RunAsync(services, args[1], Path.GetFullPath(args[2]))
                    .GetAwaiter().GetResult();
                return;
            }
            using MainForm form = new(services);
            if (args.Length == 2 && args[0] == "--render-check")
            {
                RenderCheck.Run(form, services, Path.GetFullPath(args[1]));
                return;
            }
            Application.Run(form);
        }
        catch (Exception exception)
        {
            Environment.ExitCode = 1;
            if (args.Length == 2 && args[0] == "--render-check")
            {
                Directory.CreateDirectory(args[1]);
                File.WriteAllText(Path.Combine(args[1], "render-error.txt"), exception.ToString());
            }
            else if (args.Length == 3 && args[0] == "--analyze-check")
            {
                // 实测模式不弹模态框，错误落盘便于自动化查看。
                Directory.CreateDirectory(args[2]);
                File.WriteAllText(Path.Combine(args[2], "analyze-error.txt"), exception.ToString());
            }
            else
            {
                MessageBox.Show(exception.ToString(), "PersonTrack 程序错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

