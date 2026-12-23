#nullable enable
using Vision.Desktop.Controls;

namespace Vision.Desktop.Pages;

/// <summary>检测调试页布局由 Visual Studio Designer 维护。</summary>
partial class DebugPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel root = null!;
    private FlowLayoutPanel actions = null!;
    private Button reloadRecipeButton = null!;
    private Button previewButton = null!;
    private Button clearRoiButton = null!;
    private Button publishDraftButton = null!;
    private CheckBox binaryCheck = null!;
    private ImageViewer viewer = null!;
    private PropertyGrid editor = null!;
    private Label details = null!;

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
        reloadRecipeButton = new Button();
        previewButton = new Button();
        clearRoiButton = new Button();
        publishDraftButton = new Button();
        binaryCheck = new CheckBox();
        viewer = new ImageViewer();
        editor = new PropertyGrid();
        details = new Label();
        root.SuspendLayout();
        actions.SuspendLayout();
        SuspendLayout();
        // 
        // root
        // 
        root.ColumnCount = 2;
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 310F));
        root.Controls.Add(actions, 0, 0);
        root.Controls.Add(viewer, 0, 1);
        root.Controls.Add(editor, 1, 1);
        root.Controls.Add(details, 0, 2);
        root.Dock = DockStyle.Fill;
        root.Location = new Point(0, 0);
        root.Name = "root";
        root.RowCount = 3;
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 94F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
        root.Size = new Size(1075, 770);
        root.TabIndex = 0;
        // 
        // actions
        // 
        root.SetColumnSpan(actions, 2);
        actions.Controls.Add(reloadRecipeButton);
        actions.Controls.Add(previewButton);
        actions.Controls.Add(clearRoiButton);
        actions.Controls.Add(publishDraftButton);
        actions.Controls.Add(binaryCheck);
        actions.Dock = DockStyle.Fill;
        actions.Location = new Point(3, 3);
        actions.Name = "actions";
        actions.Size = new Size(1069, 88);
        actions.TabIndex = 0;
        // 
        // reloadRecipeButton
        // 
        reloadRecipeButton.AutoSize = true;
        reloadRecipeButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        reloadRecipeButton.BackColor = Color.White;
        reloadRecipeButton.Cursor = Cursors.Hand;
        reloadRecipeButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        reloadRecipeButton.FlatStyle = FlatStyle.Flat;
        reloadRecipeButton.ForeColor = Color.FromArgb(31, 45, 61);
        reloadRecipeButton.Location = new Point(0, 0);
        reloadRecipeButton.Margin = new Padding(0, 0, 8, 4);
        reloadRecipeButton.MinimumSize = new Size(88, 34);
        reloadRecipeButton.Name = "reloadRecipeButton";
        reloadRecipeButton.Padding = new Padding(10, 3, 10, 3);
        reloadRecipeButton.Size = new Size(131, 38);
        reloadRecipeButton.TabIndex = 0;
        reloadRecipeButton.Text = "重载当前配方";
        reloadRecipeButton.UseVisualStyleBackColor = false;
        // 
        // previewButton
        // 
        previewButton.AutoSize = true;
        previewButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        previewButton.BackColor = Color.FromArgb(0, 123, 137);
        previewButton.Cursor = Cursors.Hand;
        previewButton.FlatAppearance.BorderColor = Color.FromArgb(0, 123, 137);
        previewButton.FlatStyle = FlatStyle.Flat;
        previewButton.ForeColor = Color.White;
        previewButton.Location = new Point(139, 0);
        previewButton.Margin = new Padding(0, 0, 8, 4);
        previewButton.MinimumSize = new Size(88, 34);
        previewButton.Name = "previewButton";
        previewButton.Padding = new Padding(10, 3, 10, 3);
        previewButton.Size = new Size(116, 38);
        previewButton.TabIndex = 1;
        previewButton.Text = "试运行草稿";
        previewButton.UseVisualStyleBackColor = false;
        // 
        // clearRoiButton
        // 
        clearRoiButton.AutoSize = true;
        clearRoiButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        clearRoiButton.BackColor = Color.White;
        clearRoiButton.Cursor = Cursors.Hand;
        clearRoiButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        clearRoiButton.FlatStyle = FlatStyle.Flat;
        clearRoiButton.ForeColor = Color.FromArgb(31, 45, 61);
        clearRoiButton.Location = new Point(263, 0);
        clearRoiButton.Margin = new Padding(0, 0, 8, 4);
        clearRoiButton.MinimumSize = new Size(88, 34);
        clearRoiButton.Name = "clearRoiButton";
        clearRoiButton.Padding = new Padding(10, 3, 10, 3);
        clearRoiButton.Size = new Size(131, 38);
        clearRoiButton.TabIndex = 2;
        clearRoiButton.Text = "ROI 设为整图";
        clearRoiButton.UseVisualStyleBackColor = false;
        // 
        // publishDraftButton
        // 
        publishDraftButton.AutoSize = true;
        publishDraftButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        publishDraftButton.BackColor = Color.White;
        publishDraftButton.Cursor = Cursors.Hand;
        publishDraftButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        publishDraftButton.FlatStyle = FlatStyle.Flat;
        publishDraftButton.ForeColor = Color.FromArgb(31, 45, 61);
        publishDraftButton.Location = new Point(402, 0);
        publishDraftButton.Margin = new Padding(0, 0, 8, 4);
        publishDraftButton.MinimumSize = new Size(88, 34);
        publishDraftButton.Name = "publishDraftButton";
        publishDraftButton.Padding = new Padding(10, 3, 10, 3);
        publishDraftButton.Size = new Size(131, 38);
        publishDraftButton.TabIndex = 3;
        publishDraftButton.Text = "前往发布草稿";
        publishDraftButton.UseVisualStyleBackColor = false;
        // 
        // binaryCheck
        // 
        binaryCheck.AutoSize = true;
        binaryCheck.Location = new Point(545, 8);
        binaryCheck.Margin = new Padding(4, 8, 0, 0);
        binaryCheck.Name = "binaryCheck";
        binaryCheck.Size = new Size(106, 24);
        binaryCheck.TabIndex = 4;
        binaryCheck.Text = "显示分割图";
        // 
        // viewer
        // 
        viewer.BackColor = Color.FromArgb(24, 36, 51);
        viewer.Dock = DockStyle.Fill;
        viewer.EmptyText = "打开图片或加载示例，开始离线检测";
        viewer.ImageRoi = new Rectangle(0, 0, 0, 0);
        viewer.Location = new Point(3, 97);
        viewer.Name = "viewer";
        viewer.RoiEditingEnabled = true;
        viewer.Size = new Size(759, 618);
        viewer.TabIndex = 1;
        // 
        // editor
        // 
        editor.Dock = DockStyle.Fill;
        editor.Location = new Point(768, 97);
        editor.Name = "editor";
        editor.Size = new Size(304, 618);
        editor.TabIndex = 2;
        editor.ToolbarVisible = false;
        // 
        // details
        // 
        details.AutoSize = true;
        root.SetColumnSpan(details, 2);
        details.Dock = DockStyle.Fill;
        details.Font = new Font("Microsoft YaHei UI", 9F);
        details.ForeColor = Color.FromArgb(31, 45, 61);
        details.Location = new Point(0, 718);
        details.Margin = new Padding(0, 0, 0, 10);
        details.MaximumSize = new Size(1000, 0);
        details.Name = "details";
        details.Size = new Size(1000, 42);
        details.TabIndex = 3;
        details.Text = "从生产页加载图片后，可在此框选 ROI 并试运行。";
        // 
        // DebugPage
        // 
        Controls.Add(root);
        Name = "DebugPage";
        Size = new Size(1075, 770);
        root.ResumeLayout(false);
        root.PerformLayout();
        actions.ResumeLayout(false);
        actions.PerformLayout();
        ResumeLayout(false);
    }

    #endregion
}
