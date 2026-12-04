using System.Security.Cryptography;
using Vision.Core.Models;
using Vision.Desktop.Controls;

namespace Vision.Desktop.Pages;

/// <summary>编辑草稿、发布新版本、显式启用三个动作分别处理。</summary>
public sealed class RecipePage : UserControl
{
    private readonly ApplicationServices services;
    private readonly ListBox recipeList = new() { Dock = DockStyle.Fill, IntegralHeight = false, BorderStyle = BorderStyle.None };
    private readonly PropertyGrid editor = new() { Dock = DockStyle.Fill, ToolbarVisible = false, HelpVisible = true };
    private readonly Label message = UiStyle.TextLabel("修改的是草稿，发布和启用后才影响生产。", 9);
    private readonly Button publishButton;
    private readonly Button activateButton;
    private List<InspectionRecipe> recipes = new();

    public event Action<InspectionRecipe>? RecipeActivated;
    public event Action<Exception>? Failed;

    public RecipePage(ApplicationServices services)
    {
        this.services = services;
        Dock = DockStyle.Fill;
        TableLayoutPanel root = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        FlowLayoutPanel actions = new() { Dock = DockStyle.Fill };
        actions.Controls.Add(UiStyle.Button("刷新列表", async (_, _) => await RefreshSafelyAsync()));
        actions.Controls.Add(UiStyle.Button("复制为新产品", (_, _) => CopyAsNewRecipe()));
        actions.Controls.Add(UiStyle.Button("导入 ONNX", async (_, _) => await ImportModelAsync()));
        publishButton = UiStyle.Button("发布新版本", async (_, _) => await PublishAsync(), true);
        activateButton = UiStyle.Button("启用选中版本", (_, _) => ActivateSelected());
        actions.Controls.Add(publishButton);
        actions.Controls.Add(activateButton);
        root.Controls.Add(actions, 0, 0);
        root.SetColumnSpan(actions, 2);
        root.Controls.Add(recipeList, 0, 1);
        editor.Margin = new Padding(12, 0, 0, 0);
        root.Controls.Add(editor, 1, 1);
        message.Dock = DockStyle.Fill;
        root.Controls.Add(message, 0, 2);
        root.SetColumnSpan(message, 2);
        Controls.Add(root);
        recipeList.SelectedIndexChanged += (_, _) => LoadSelectedDraft();
        editor.PropertyValueChanged += (_, _) => message.Text = "草稿已修改；当前生产配方未改变。发布后再启用。";
    }

    public async Task RefreshAsync()
    {
        recipes = (await services.Recipes.ReadAllAsync()).ToList();
        recipeList.Items.Clear();
        foreach (InspectionRecipe recipe in recipes)
            recipeList.Items.Add($"{recipe.Name}  /  V{recipe.Version}");
        if (recipes.Count > 0) recipeList.SelectedIndex = 0;
    }

    public void SetDraft(InspectionRecipe draft)
    {
        editor.SelectedObject = draft.Copy();
        message.Text = "已载入调试草稿。发布后可选择新版本启用。";
    }

    public void SetState(StationState state)
    {
        publishButton.Enabled = state == StationState.Ready;
        activateButton.Enabled = state == StationState.Ready;
    }

    private async Task RefreshSafelyAsync()
    {
        try { await RefreshAsync(); }
        catch (Exception exception) { Failed?.Invoke(exception); }
    }

    private void LoadSelectedDraft()
    {
        if (recipeList.SelectedIndex < 0) return;
        editor.SelectedObject = recipes[recipeList.SelectedIndex].Copy();
        message.Text = "修改的是草稿；列表中的已发布版本不会被覆盖。";
    }

    private void CopyAsNewRecipe()
    {
        InspectionRecipe copy = editor.SelectedObject is InspectionRecipe current ? current.Copy() : services.ActiveRecipe.Copy();
        copy.Id = "product-" + Guid.NewGuid().ToString("N")[..12];
        copy.Name += "（副本）";
        copy.Version = 1;
        editor.SelectedObject = copy;
        message.Text = "已创建新产品草稿，请修改名称和参数，然后发布。";
    }

    private async Task PublishAsync()
    {
        try
        {
            EnsureIdle();
            if (editor.SelectedObject is not InspectionRecipe draft) return;
            publishButton.Enabled = false;
            InspectionRecipe published = await services.Recipes.PublishAsync(draft);
            services.Log.Write($"发布配方：{published.Id} V{published.Version}");
            await RefreshAsync();
            recipeList.SelectedIndex = recipes.FindIndex(recipe => recipe.Id == published.Id && recipe.Version == published.Version);
            message.Text = $"V{published.Version} 已发布。点击“启用选中版本”应用到生产。";
        }
        catch (Exception exception) { Failed?.Invoke(exception); }
        finally { SetState(services.Station.State); }
    }

    private void ActivateSelected()
    {
        try
        {
            EnsureIdle();
            if (recipeList.SelectedIndex < 0) return;
            InspectionRecipe selected = recipes[recipeList.SelectedIndex].Copy();
            RecipeActivated?.Invoke(selected);
            message.Text = $"当前已启用：{selected.Name} V{selected.Version}。";
        }
        catch (Exception exception) { Failed?.Invoke(exception); }
    }

    private void EnsureIdle()
    {
        if (services.Station.State != StationState.Ready || services.IsOnline)
            throw new InvalidOperationException("工位就绪后才能发布或切换配方。");
    }

    private async Task ImportModelAsync()
    {
        try
        {
            EnsureIdle();
            if (editor.SelectedObject is not InspectionRecipe draft) return;
            using OpenFileDialog picker = new() { Filter = "ONNX 模型|*.onnx", Title = "导入 YOLOv8 模型" };
            if (picker.ShowDialog(this) != DialogResult.OK) return;
            string imported = await Task.Run(() => CopyModel(picker.FileName));
            if (editor.SelectedObject != draft) return;
            draft.Algorithm = AlgorithmKind.Yolo;
            draft.ModelFile = imported;
            editor.Refresh();
            message.Text = "模型已导入。请填写输入宽高、类别映射，再到检测调试页试运行。";
        }
        catch (Exception error) { Failed?.Invoke(error); }
    }

    private string CopyModel(string source)
    {
        byte[] contents = File.ReadAllBytes(source);
        using OpenCvSharp.Dnn.Net? model = OpenCvSharp.Dnn.CvDnn.ReadNetFromOnnx(contents);
        if (model is null)
            throw new InvalidDataException("无法加载 ONNX 模型。");
        // 内容标识使新版模型不会替换旧配方所用文件。
        string name = Convert.ToHexString(SHA256.HashData(contents)).ToLowerInvariant() + ".onnx";
        string destination = Path.Combine(services.Paths.Models, name);
        if (File.Exists(destination)) return name;
        string temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temporary, contents);
            File.Move(temporary, destination, overwrite: true);
            return name;
        }
        finally { File.Delete(temporary); }
    }
}
