using System.Security.Cryptography;
using System.Text;
using Vision.Desktop.Diagnostics;
using Vision.Desktop.Forms;
using Vision.Infrastructure.Storage;

namespace Vision.Desktop;

internal static class Program
{
    /// <summary>保持 STA 入口，启动失败会显示原因；不自动连接任何生产设备。</summary>
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try
        {
            AppPaths paths = AppPaths.CreateDefault();
            string identity = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(paths.Root.ToUpperInvariant())));
            using Mutex instance = new(true, @"Local\VisionStation-" + identity, out bool firstInstance);
            if (!firstInstance)
            {
                MessageBox.Show("同一数据目录的程序已经运行，请使用现有窗口。", "VisionStation");
                return;
            }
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
            // 诊断模式通过文件返回错误，不用模态窗口阻塞自动验证。
            if (args.Length == 2 && args[0] == "--render-check")
            {
                Directory.CreateDirectory(args[1]);
                File.WriteAllText(Path.Combine(args[1], "render-error.txt"), exception.ToString());
            }
            else
            {
                MessageBox.Show(exception.ToString(), "程序错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
