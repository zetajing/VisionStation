#nullable enable

namespace Vision.Desktop.Pages;

/// <summary>配方管理页布局由 Visual Studio Designer 维护。</summary>
partial class RecipePage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel root = null!;
    private FlowLayoutPanel actions = null!;
    private Button refreshButton = null!;
    private Button copyRecipeButton = null!;
    private Button importModelButton = null!;
    private Button publishButton = null!;
    private Button activateButton = null!;
    private ListBox recipeList = null!;
    private PropertyGrid editor = null!;
    private Label message = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    #region Component Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        root = new TableLayoutPanel();
        actions = new FlowLayoutPanel();
        refreshButton = new Button();
        copyRecipeButton = new Button();
        importModelButton = new Button();
        publishButton = new Button();
        activateButton = new Button();
        recipeList = new ListBox();
        editor = new PropertyGrid();
        message = new Label();
        root.SuspendLayout();
        actions.SuspendLayout();
        SuspendLayout();
        //
        // root
        //
        root.ColumnCount = 2;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowCount = 3;
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        root.Dock = DockStyle.Fill;
        //
        // actions
        //
        actions.Dock = DockStyle.Fill;
        refreshButton.AutoSize = true;
        refreshButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        refreshButton.BackColor = Color.White;
        refreshButton.Cursor = Cursors.Hand;
        refreshButton.FlatStyle = FlatStyle.Flat;
        refreshButton.ForeColor = Color.FromArgb(31, 45, 61);
        refreshButton.Margin = new Padding(0, 0, 8, 4);
        refreshButton.MinimumSize = new Size(88, 34);
        refreshButton.Padding = new Padding(10, 3, 10, 3);
        refreshButton.Text = "刷新列表";
        refreshButton.UseVisualStyleBackColor = false;
        refreshButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        copyRecipeButton.AutoSize = true;
        copyRecipeButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        copyRecipeButton.BackColor = Color.White;
        copyRecipeButton.Cursor = Cursors.Hand;
        copyRecipeButton.FlatStyle = FlatStyle.Flat;
        copyRecipeButton.ForeColor = Color.FromArgb(31, 45, 61);
        copyRecipeButton.Margin = new Padding(0, 0, 8, 4);
        copyRecipeButton.MinimumSize = new Size(88, 34);
        copyRecipeButton.Padding = new Padding(10, 3, 10, 3);
        copyRecipeButton.Text = "复制为新产品";
        copyRecipeButton.UseVisualStyleBackColor = false;
        copyRecipeButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        importModelButton.AutoSize = true;
        importModelButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        importModelButton.BackColor = Color.White;
        importModelButton.Cursor = Cursors.Hand;
        importModelButton.FlatStyle = FlatStyle.Flat;
        importModelButton.ForeColor = Color.FromArgb(31, 45, 61);
        importModelButton.Margin = new Padding(0, 0, 8, 4);
        importModelButton.MinimumSize = new Size(88, 34);
        importModelButton.Padding = new Padding(10, 3, 10, 3);
        importModelButton.Text = "导入 ONNX";
        importModelButton.UseVisualStyleBackColor = false;
        importModelButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        publishButton.AutoSize = true;
        publishButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        publishButton.BackColor = Color.FromArgb(0, 123, 137);
        publishButton.Cursor = Cursors.Hand;
        publishButton.FlatStyle = FlatStyle.Flat;
        publishButton.ForeColor = Color.White;
        publishButton.Margin = new Padding(0, 0, 8, 4);
        publishButton.MinimumSize = new Size(88, 34);
        publishButton.Padding = new Padding(10, 3, 10, 3);
        publishButton.Text = "发布新版本";
        publishButton.UseVisualStyleBackColor = false;
        publishButton.FlatAppearance.BorderColor = Color.FromArgb(0, 123, 137);
        activateButton.AutoSize = true;
        activateButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        activateButton.BackColor = Color.White;
        activateButton.Cursor = Cursors.Hand;
        activateButton.FlatStyle = FlatStyle.Flat;
        activateButton.ForeColor = Color.FromArgb(31, 45, 61);
        activateButton.Margin = new Padding(0, 0, 8, 4);
        activateButton.MinimumSize = new Size(88, 34);
        activateButton.Padding = new Padding(10, 3, 10, 3);
        activateButton.Text = "启用选中版本";
        activateButton.UseVisualStyleBackColor = false;
        activateButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        actions.Controls.Add(refreshButton);
        actions.Controls.Add(copyRecipeButton);
        actions.Controls.Add(importModelButton);
        actions.Controls.Add(publishButton);
        actions.Controls.Add(activateButton);
        //
        // recipeList
        //
        recipeList.BorderStyle = BorderStyle.None;
        recipeList.Dock = DockStyle.Fill;
        recipeList.IntegralHeight = false;
        //
        // editor
        //
        editor.Dock = DockStyle.Fill;
        editor.HelpVisible = true;
        editor.Margin = new Padding(12, 0, 0, 0);
        editor.ToolbarVisible = false;
        //
        // message
        //
        message.AutoSize = true;
        message.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
        message.ForeColor = Color.FromArgb(31, 45, 61);
        message.Margin = new Padding(0, 0, 0, 10);
        message.Text = "修改的是草稿，发布和启用后才影响生产。";
        message.Dock = DockStyle.Fill;
        root.Controls.Add(actions, 0, 0);
        root.Controls.Add(recipeList, 0, 1);
        root.Controls.Add(editor, 1, 1);
        root.Controls.Add(message, 0, 2);
        root.SetColumnSpan(actions, 2);
        root.SetColumnSpan(message, 2);
        Controls.Add(root);
        Dock = DockStyle.Fill;
        root.ResumeLayout(false);
        root.PerformLayout();
        actions.ResumeLayout(false);
        actions.PerformLayout();
        ResumeLayout(false);
    }

    #endregion
}
