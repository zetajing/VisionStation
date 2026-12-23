#nullable enable

namespace Vision.Desktop.Pages;

/// <summary>历史记录页布局由 Visual Studio Designer 维护。</summary>
partial class HistoryPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel root = null!;
    private FlowLayoutPanel actions = null!;
    private Button refreshButton = null!;
    private Button viewSelectedButton = null!;
    private Button reinspectButton = null!;
    private Button openImageFolderButton = null!;
    private DataGridView grid = null!;
    private DataGridViewTextBoxColumn timeColumn = null!;
    private DataGridViewTextBoxColumn recipeColumn = null!;
    private DataGridViewTextBoxColumn sourceColumn = null!;
    private DataGridViewTextBoxColumn statusColumn = null!;
    private DataGridViewTextBoxColumn verdictColumn = null!;
    private DataGridViewTextBoxColumn countColumn = null!;
    private DataGridViewTextBoxColumn elapsedColumn = null!;
    private DataGridViewTextBoxColumn requestColumn = null!;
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
        DataGridViewCellStyle dataGridViewCellStyle1 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle2 = new DataGridViewCellStyle();
        DataGridViewCellStyle dataGridViewCellStyle3 = new DataGridViewCellStyle();
        root = new TableLayoutPanel();
        actions = new FlowLayoutPanel();
        refreshButton = new Button();
        viewSelectedButton = new Button();
        reinspectButton = new Button();
        openImageFolderButton = new Button();
        grid = new DataGridView();
        timeColumn = new DataGridViewTextBoxColumn();
        recipeColumn = new DataGridViewTextBoxColumn();
        sourceColumn = new DataGridViewTextBoxColumn();
        statusColumn = new DataGridViewTextBoxColumn();
        verdictColumn = new DataGridViewTextBoxColumn();
        countColumn = new DataGridViewTextBoxColumn();
        elapsedColumn = new DataGridViewTextBoxColumn();
        requestColumn = new DataGridViewTextBoxColumn();
        message = new Label();
        root.SuspendLayout();
        actions.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)grid).BeginInit();
        SuspendLayout();
        //
        // root
        //
        root.ColumnCount = 1;
        root.RowCount = 3;
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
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
        refreshButton.Text = "刷新记录";
        refreshButton.UseVisualStyleBackColor = false;
        refreshButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        viewSelectedButton.AutoSize = true;
        viewSelectedButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        viewSelectedButton.BackColor = Color.White;
        viewSelectedButton.Cursor = Cursors.Hand;
        viewSelectedButton.FlatStyle = FlatStyle.Flat;
        viewSelectedButton.ForeColor = Color.FromArgb(31, 45, 61);
        viewSelectedButton.Margin = new Padding(0, 0, 8, 4);
        viewSelectedButton.MinimumSize = new Size(88, 34);
        viewSelectedButton.Padding = new Padding(10, 3, 10, 3);
        viewSelectedButton.Text = "查看所选结果";
        viewSelectedButton.UseVisualStyleBackColor = false;
        viewSelectedButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        reinspectButton.AutoSize = true;
        reinspectButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        reinspectButton.BackColor = Color.White;
        reinspectButton.Cursor = Cursors.Hand;
        reinspectButton.FlatStyle = FlatStyle.Flat;
        reinspectButton.ForeColor = Color.FromArgb(31, 45, 61);
        reinspectButton.Margin = new Padding(0, 0, 8, 4);
        reinspectButton.MinimumSize = new Size(88, 34);
        reinspectButton.Padding = new Padding(10, 3, 10, 3);
        reinspectButton.Text = "用当前配方重检";
        reinspectButton.UseVisualStyleBackColor = false;
        reinspectButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        openImageFolderButton.AutoSize = true;
        openImageFolderButton.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        openImageFolderButton.BackColor = Color.White;
        openImageFolderButton.Cursor = Cursors.Hand;
        openImageFolderButton.FlatStyle = FlatStyle.Flat;
        openImageFolderButton.ForeColor = Color.FromArgb(31, 45, 61);
        openImageFolderButton.Margin = new Padding(0, 0, 8, 4);
        openImageFolderButton.MinimumSize = new Size(88, 34);
        openImageFolderButton.Padding = new Padding(10, 3, 10, 3);
        openImageFolderButton.Text = "打开存图目录";
        openImageFolderButton.UseVisualStyleBackColor = false;
        openImageFolderButton.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        actions.Controls.Add(refreshButton);
        actions.Controls.Add(viewSelectedButton);
        actions.Controls.Add(reinspectButton);
        actions.Controls.Add(openImageFolderButton);
        //
        // grid
        //
        dataGridViewCellStyle1.BackColor = Color.FromArgb(228, 236, 243);
        dataGridViewCellStyle1.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
        dataGridViewCellStyle1.ForeColor = Color.FromArgb(31, 45, 61);
        grid.ColumnHeadersDefaultCellStyle = dataGridViewCellStyle1;
        dataGridViewCellStyle2.SelectionBackColor = Color.FromArgb(220, 240, 241);
        dataGridViewCellStyle2.SelectionForeColor = Color.FromArgb(31, 45, 61);
        grid.DefaultCellStyle = dataGridViewCellStyle2;
        dataGridViewCellStyle3.BackColor = Color.FromArgb(248, 250, 252);
        grid.AlternatingRowsDefaultCellStyle = dataGridViewCellStyle3;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.AutoGenerateColumns = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.None;
        grid.ColumnHeadersHeight = 38;
        grid.Columns.AddRange(new DataGridViewColumn[] { timeColumn, recipeColumn, sourceColumn, statusColumn, verdictColumn, countColumn, elapsedColumn, requestColumn });
        grid.Dock = DockStyle.Fill;
        grid.EnableHeadersVisualStyles = false;
        grid.MultiSelect = false;
        grid.ReadOnly = true;
        grid.RowHeadersVisible = false;
        grid.RowTemplate.Height = 34;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        timeColumn.HeaderText = "时间";
        timeColumn.Name = "timeColumn";
        timeColumn.FillWeight = 145F;
        recipeColumn.HeaderText = "产品 / 版本";
        recipeColumn.Name = "recipeColumn";
        recipeColumn.FillWeight = 150F;
        sourceColumn.HeaderText = "来源";
        sourceColumn.Name = "sourceColumn";
        statusColumn.HeaderText = "执行";
        statusColumn.Name = "statusColumn";
        verdictColumn.HeaderText = "判定";
        verdictColumn.Name = "verdictColumn";
        countColumn.HeaderText = "数量";
        countColumn.Name = "countColumn";
        elapsedColumn.HeaderText = "耗时(ms)";
        elapsedColumn.Name = "elapsedColumn";
        requestColumn.HeaderText = "请求编号";
        requestColumn.Name = "requestColumn";
        requestColumn.FillWeight = 160F;
        //
        // message
        //
        message.AutoSize = true;
        message.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
        message.ForeColor = Color.FromArgb(31, 45, 61);
        message.Margin = new Padding(0, 0, 0, 10);
        message.Text = "最近 200 条检测记录。双击可查看对应图像。";
        message.Dock = DockStyle.Fill;
        root.Controls.Add(actions, 0, 0);
        root.Controls.Add(grid, 0, 1);
        root.Controls.Add(message, 0, 2);
        Controls.Add(root);
        Dock = DockStyle.Fill;
        root.ResumeLayout(false);
        root.PerformLayout();
        actions.ResumeLayout(false);
        actions.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)grid).EndInit();
        ResumeLayout(false);
    }

    #endregion
}
