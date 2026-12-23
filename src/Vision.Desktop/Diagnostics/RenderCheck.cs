using System.Drawing.Imaging;
using System.Text.Json;
using Vision.Core.Models;
using Vision.Desktop.Forms;

namespace Vision.Desktop.Diagnostics;

/// <summary>使用真实窗体生成截图并走一遍交互流程，便于离线检查布局与资源释放。</summary>
internal static class RenderCheck
{
    public static void Run(MainForm form, ApplicationServices services, string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        form.ShowInTaskbar = false;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-5000, -5000);
        form.Shown += async (_, _) =>
        {
            try
            {
                await form.Initialization;
                await form.RunInspectionAsync(false);
                Save(form, "生产运行", new Size(1280, 800), outputDirectory, "production-1280.png");
                Save(form, "生产运行", new Size(1600, 900), outputDirectory, "production-1600.png");
                Save(form, "配方管理", new Size(1280, 800), outputDirectory, "recipes-1280.png");
                Save(form, "检测调试", new Size(1280, 800), outputDirectory, "debug-1280.png");
                Save(form, "历史记录", new Size(1280, 800), outputDirectory, "history-1280.png");
                Save(form, "相机与设备", new Size(1280, 800), outputDirectory, "devices-1280.png");
                Save(form, "标定管理", new Size(1280, 800), outputDirectory, "calibration-1280.png");
                Save(form, "系统设置", new Size(1280, 800), outputDirectory, "system-1280.png");

                // 发布与启用分离；此处验证发布不会偷偷修改正在使用的配方。
                int activeVersion = services.ActiveRecipe.Version;
                InspectionRecipe draft = services.ActiveRecipe.Copy();
                draft.ExpectedCount = 2;
                InspectionRecipe published = await services.Recipes.PublishAsync(draft);
                if (published.Version <= activeVersion || services.ActiveRecipe.ExpectedCount != 3)
                    throw new InvalidOperationException("配方发布影响了当前启用的版本。");

                form.ShowPage("生产运行");
                await form.RunInspectionAsync(true);
                if (services.Station.State != StationState.WaitingForAcknowledgement)
                    throw new InvalidOperationException("模拟请求没有进入等待确认状态。");
                await form.AcknowledgeAsync();
                form.LoadImage(Path.Combine(services.Paths.Samples, "02_NG_2-parts.png"), "渲染验证");
                await form.RunInspectionAsync(false);
                Save(form, "生产运行", new Size(1280, 800), outputDirectory, "production-ng-1280.png");
                IReadOnlyList<InspectionResult> results = await services.Results.ReadRecentAsync(20, CancellationToken.None);
                if (!results.Any(result => result.Verdict == QualityVerdict.OK) || !results.Any(result => result.Verdict == QualityVerdict.NG))
                    throw new InvalidOperationException("没有产生预期的 OK 和 NG 记录。");
                File.WriteAllText(Path.Combine(outputDirectory, "render-report.json"), JsonSerializer.Serialize(new
                {
                    Passed = true, Records = results.Count, State = services.Station.State.ToString(),
                    Viewports = new[] { "1280x800", "1600x900" }, HardwareConnected = false,
                    RecipeVersions = (await services.Recipes.ReadAllAsync()).Count
                }, new JsonSerializerOptions { WriteIndented = true }));
            }
            catch (Exception exception)
            {
                Environment.ExitCode = 1;
                File.WriteAllText(Path.Combine(outputDirectory, "render-error.txt"), exception.ToString());
            }
            finally { form.Close(); }
        };
        Application.Run(form);
    }

    private static void Save(MainForm form, string page, Size size, string directory, string name)
    {
        form.ClientSize = size;
        form.ShowPage(page);
        form.PerformLayout();
        form.Refresh();
        using Bitmap bitmap = new(form.Width, form.Height);
        form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
        bitmap.Save(Path.Combine(directory, name), ImageFormat.Png);
    }
}
