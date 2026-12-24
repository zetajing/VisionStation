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
            else
            {
                MessageBox.Show(exception.ToString(), "PersonTrack 程序错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

