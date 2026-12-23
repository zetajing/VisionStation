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
        root.Controls.Add(actions, 0, 0);
        root.Controls.Add(recipeList, 0, 1);
        root.Controls.Add(editor, 1, 1);
        root.Controls.Add(message, 0, 2);
        root.Dock = DockStyle.Fill;
        root.Location = new Point(0, 0);
        root.Name = "root";
        root.RowCount = 3;
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        root.Size = new Size(1075, 770);
        root.TabIndex = 0;
        // 
        // actions
        // 
        root.SetColumnSpan(actions, 2);
        actions.Controls.Add(refreshButton);
        actions.Controls.Add(copyRecipeButton);
        actions.Controls.Add(importModelButton);
        actions.Controls.Add(publishButton);
        actions.Controls.Add(activateButton);
        actions.Dock = DockStyle.Fill;
        actions.Location = new Point(3, 3);
        actions.Name = "actions";
        actions.Size = new Size(1069, 84);
        actions.TabIndex = 0;
        // 
        // refreshButton
        // 
        refreshButton.AutoSize = true;
        refreshButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        refreshButton.BackColor = Color.White;
        refreshButton.Cursor = Cursors.Hand;
        refreshButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        refreshButton.FlatStyle = FlatStyle.Flat;
        refreshButton.ForeColor = Color.FromArgb(31, 45, 61);
        refreshButton.Location = new Point(0, 0);
        refreshButton.Margin = new Padding(0, 0, 8, 4);
        refreshButton.MinimumSize = new Size(88, 34);
        refreshButton.Name = "refreshButton";
        refreshButton.Padding = new Padding(10, 3, 10, 3);
        refreshButton.Size = new Size(101, 38);
        refreshButton.TabIndex = 0;
        refreshButton.Text = "刷新列表";
        refreshButton.UseVisualStyleBackColor = false;
        // 
        // copyRecipeButton
        // 
        copyRecipeButton.AutoSize = true;
        copyRecipeButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        copyRecipeButton.BackColor = Color.White;
        copyRecipeButton.Cursor = Cursors.Hand;
        copyRecipeButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        copyRecipeButton.FlatStyle = FlatStyle.Flat;
        copyRecipeButton.ForeColor = Color.FromArgb(31, 45, 61);
        copyRecipeButton.Location = new Point(109, 0);
        copyRecipeButton.Margin = new Padding(0, 0, 8, 4);
        copyRecipeButton.MinimumSize = new Size(88, 34);
        copyRecipeButton.Name = "copyRecipeButton";
        copyRecipeButton.Padding = new Padding(10, 3, 10, 3);
        copyRecipeButton.Size = new Size(131, 38);
        copyRecipeButton.TabIndex = 1;
        copyRecipeButton.Text = "复制为新产品";
        copyRecipeButton.UseVisualStyleBackColor = false;
        // 
        // importModelButton
        // 
        importModelButton.AutoSize = true;
        importModelButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        importModelButton.BackColor = Color.White;
        importModelButton.Cursor = Cursors.Hand;
        importModelButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        importModelButton.FlatStyle = FlatStyle.Flat;
        importModelButton.ForeColor = Color.FromArgb(31, 45, 61);
        importModelButton.Location = new Point(248, 0);
        importModelButton.Margin = new Padding(0, 0, 8, 4);
        importModelButton.MinimumSize = new Size(88, 34);
        importModelButton.Name = "importModelButton";
        importModelButton.Padding = new Padding(10, 3, 10, 3);
        importModelButton.Size = new Size(121, 38);
        importModelButton.TabIndex = 2;
        importModelButton.Text = "导入 ONNX";
        importModelButton.UseVisualStyleBackColor = false;
        // 
        // publishButton
        // 
        publishButton.AutoSize = true;
        publishButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        publishButton.BackColor = Color.FromArgb(0, 123, 137);
        publishButton.Cursor = Cursors.Hand;
        publishButton.FlatAppearance.BorderColor = Color.FromArgb(0, 123, 137);
        publishButton.FlatStyle = FlatStyle.Flat;
        publishButton.ForeColor = Color.White;
        publishButton.Location = new Point(377, 0);
        publishButton.Margin = new Padding(0, 0, 8, 4);
        publishButton.MinimumSize = new Size(88, 34);
        publishButton.Name = "publishButton";
        publishButton.Padding = new Padding(10, 3, 10, 3);
        publishButton.Size = new Size(116, 38);
        publishButton.TabIndex = 3;
        publishButton.Text = "发布新版本";
        publishButton.UseVisualStyleBackColor = false;
        // 
        // activateButton
        // 
        activateButton.AutoSize = true;
        activateButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        activateButton.BackColor = Color.White;
        activateButton.Cursor = Cursors.Hand;
        activateButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        activateButton.FlatStyle = FlatStyle.Flat;
        activateButton.ForeColor = Color.FromArgb(31, 45, 61);
        activateButton.Location = new Point(501, 0);
        activateButton.Margin = new Padding(0, 0, 8, 4);
        activateButton.MinimumSize = new Size(88, 34);
        activateButton.Name = "activateButton";
        activateButton.Padding = new Padding(10, 3, 10, 3);
        activateButton.Size = new Size(131, 38);
        activateButton.TabIndex = 4;
        activateButton.Text = "启用选中版本";
        activateButton.UseVisualStyleBackColor = false;
        // 
        // recipeList
        // 
        recipeList.BorderStyle = BorderStyle.None;
        recipeList.Dock = DockStyle.Fill;
        recipeList.IntegralHeight = false;
        recipeList.Location = new Point(3, 93);
        recipeList.Name = "recipeList";
        recipeList.Size = new Size(254, 638);
        recipeList.TabIndex = 1;
        // 
        // editor
        // 
        editor.Dock = DockStyle.Fill;
        editor.Location = new Point(272, 90);
        editor.Margin = new Padding(12, 0, 0, 0);
        editor.Name = "editor";
        editor.Size = new Size(803, 644);
        editor.TabIndex = 2;
        editor.ToolbarVisible = false;
        // 
        // message
        // 
        message.AutoSize = true;
        root.SetColumnSpan(message, 2);
        message.Dock = DockStyle.Fill;
        message.Font = new Font("Microsoft YaHei UI", 9F);
        message.ForeColor = Color.FromArgb(31, 45, 61);
        message.Location = new Point(0, 734);
        message.Margin = new Padding(0, 0, 0, 10);
        message.Name = "message";
        message.Size = new Size(1075, 26);
        message.TabIndex = 3;
        message.Text = "修改的是草稿，发布和启用后才影响生产。";
        // 
        // RecipePage
        // 
        Controls.Add(root);
        Name = "RecipePage";
        Size = new Size(1075, 770);
        root.ResumeLayout(false);
        root.PerformLayout();
        actions.ResumeLayout(false);
        actions.PerformLayout();
        ResumeLayout(false);
    }

    #endregion
}
