#nullable enable

namespace Vision.Desktop.Pages;

/// <summary>报警日志页布局由 Visual Studio Designer 维护。</summary>
partial class LogPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel layout = null!;
    private FlowLayoutPanel actions = null!;
    private Button refreshButton = null!;
    private TextBox text = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing) components?.Dispose();
        base.Dispose(disposing);
    }

    #region Component Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        layout = new TableLayoutPanel();
        actions = new FlowLayoutPanel();
        refreshButton = new Button();
        text = new TextBox();
        layout.SuspendLayout();
        actions.SuspendLayout();
        SuspendLayout();
        // 
        // layout
        // 
        layout.ColumnCount = 1;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 20F));
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(text, 0, 1);
        layout.Dock = DockStyle.Fill;
        layout.Location = new Point(0, 0);
        layout.Name = "layout";
        layout.RowCount = 2;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Size = new Size(1075, 770);
        layout.TabIndex = 0;
        // 
        // actions
        // 
        actions.Controls.Add(refreshButton);
        actions.Dock = DockStyle.Fill;
        actions.Location = new Point(3, 3);
        actions.Name = "actions";
        actions.Size = new Size(1069, 44);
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
        refreshButton.Text = "刷新日志";
        refreshButton.UseVisualStyleBackColor = false;
        // 
        // text
        // 
        text.BackColor = Color.White;
        text.BorderStyle = BorderStyle.None;
        text.Dock = DockStyle.Fill;
        text.Font = new Font("Consolas", 10F);
        text.Location = new Point(3, 53);
        text.Multiline = true;
        text.Name = "text";
        text.ReadOnly = true;
        text.ScrollBars = ScrollBars.Both;
        text.Size = new Size(1069, 714);
        text.TabIndex = 1;
        text.WordWrap = false;
        // 
        // LogPage
        // 
        Controls.Add(layout);
        Name = "LogPage";
        Size = new Size(1075, 770);
        layout.ResumeLayout(false);
        layout.PerformLayout();
        actions.ResumeLayout(false);
        actions.PerformLayout();
        ResumeLayout(false);
    }

    #endregion
}
