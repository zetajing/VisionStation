namespace Vision.Training;

internal static class Program
{
    [STAThread]
    private static void Main(string[] arguments)
    {
        ApplicationConfiguration.Initialize();
        if (arguments is ["--check", string directory])
        {
            Environment.ExitCode = TrainingCheck.Run(directory);
            return;
        }
        // 单窗口管理标注项目，避免两个窗口同时覆盖自动保存的标签。
        using Mutex instance = new(true, @"Local\VisionStation-Training", out bool first);
        if (!first)
        {
            MessageBox.Show("标注与训练工具已打开，请使用现有窗口。", "VisionStation");
            return;
        }
        Application.Run(new TrainingForm());
    }
}
