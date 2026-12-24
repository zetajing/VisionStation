#nullable enable
using PersonTrack.Desktop.Controls;

namespace PersonTrack.Desktop.Pages;

partial class DoorSettingPage
{
    private System.ComponentModel.IContainer? components;
    private TableLayoutPanel layout = null!;
    private FlowLayoutPanel toolbar = null!;
    private Label cameraLabel = null!;
    private ComboBox cameraCombo = null!;
    private Button loadFrameButton = null!;
    private Button singleLineButton = null!;
    private Button doubleLineButton = null!;
    private Button deleteButton = null!;
    private Button saveButton = null!;
    private TableLayoutPanel body = null!;
    private VideoCanvas canvas = null!;
    private TableLayoutPanel sideLayout = null!;
    private Label doorsTitle = null!;
    private ListBox doorList = null!;
    private TableLayoutPanel propertyPanel = null!;
    private Label nameLabel = null!;
    private TextBox nameBox = null!;
    private Label modeLabel = null!;
    private Label modeValueLabel = null!;
    private Label timeoutLabel = null!;
    private NumericUpDown timeoutBox = null!;
    private CheckBox reversedCheck = null!;
    private CheckBox enabledCheck = null!;
    private Label insideAreaLabel = null!;
    private ComboBox insideAreaCombo = null!;
    private Label outsideAreaLabel = null!;
    private ComboBox outsideAreaCombo = null!;
    private Label hintLabel = null!;
    private Label statusLabel = null!;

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
        toolbar = new FlowLayoutPanel();
        cameraLabel = new Label();
        cameraCombo = new ComboBox();
        loadFrameButton = new Button();
        singleLineButton = new Button();
        doubleLineButton = new Button();
        deleteButton = new Button();
        saveButton = new Button();
        body = new TableLayoutPanel();
        canvas = new VideoCanvas();
        sideLayout = new TableLayoutPanel();
        doorsTitle = new Label();
        doorList = new ListBox();
        propertyPanel = new TableLayoutPanel();
        nameLabel = new Label();
        nameBox = new TextBox();
        modeLabel = new Label();
        modeValueLabel = new Label();
        timeoutLabel = new Label();
        timeoutBox = new NumericUpDown();
        reversedCheck = new CheckBox();
        enabledCheck = new CheckBox();
        insideAreaLabel = new Label();
        insideAreaCombo = new ComboBox();
        outsideAreaLabel = new Label();
        outsideAreaCombo = new ComboBox();
        hintLabel = new Label();
        statusLabel = new Label();
        layout.SuspendLayout();
        toolbar.SuspendLayout();
        body.SuspendLayout();
        sideLayout.SuspendLayout();
        propertyPanel.SuspendLayout();
        ((System.ComponentModel.ISupportInitialize)timeoutBox).BeginInit();
        SuspendLayout();

        layout.Dock = DockStyle.Fill;
        layout.ColumnCount = 1;
        layout.RowCount = 2;
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.Controls.Add(toolbar, 0, 0);
        layout.Controls.Add(body, 0, 1);

        toolbar.Dock = DockStyle.Fill;
        toolbar.WrapContents = true;
        cameraLabel.AutoSize = true;
        cameraLabel.Text = "摄像头";
        cameraLabel.Margin = new Padding(0, 9, 4, 0);
        cameraCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        cameraCombo.Width = 130;
        cameraCombo.Margin = new Padding(0, 5, 12, 4);
        Button[] all_buttons = { loadFrameButton, singleLineButton, doubleLineButton, deleteButton, saveButton };
        foreach (Button button in all_buttons)
        {
            button.AutoSize = true;
            button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            button.MinimumSize = new Size(80, 32);
            button.Padding = new Padding(8, 2, 8, 2);
            button.FlatStyle = FlatStyle.Flat;
            button.Cursor = Cursors.Hand;
            button.BackColor = Color.White;
            button.ForeColor = UiStyle.Text;
            button.Margin = new Padding(0, 4, 6, 4);
            button.UseVisualStyleBackColor = false;
            button.FlatAppearance.BorderColor = Color.FromArgb(206, 216, 226);
        }
        saveButton.BackColor = UiStyle.Accent;
        saveButton.ForeColor = Color.White;
        saveButton.FlatAppearance.BorderColor = UiStyle.Accent;
        loadFrameButton.Text = "载入参考帧";
        singleLineButton.Text = "画单线";
        doubleLineButton.Text = "画双线";
        deleteButton.Text = "删除选中";
        saveButton.Text = "保存计数线";
        toolbar.Controls.Add(cameraLabel);
        toolbar.Controls.Add(cameraCombo);
        toolbar.Controls.Add(loadFrameButton);
        toolbar.Controls.Add(singleLineButton);
        toolbar.Controls.Add(doubleLineButton);
        toolbar.Controls.Add(deleteButton);
        toolbar.Controls.Add(saveButton);

        body.Dock = DockStyle.Fill;
        body.ColumnCount = 2;
        body.RowCount = 1;
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320F));
        body.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        body.Controls.Add(canvas, 0, 0);
        body.Controls.Add(sideLayout, 1, 0);
        canvas.Dock = DockStyle.Fill;
        canvas.Margin = new Padding(0, 0, 8, 0);

        sideLayout.Dock = DockStyle.Fill;
        sideLayout.ColumnCount = 1;
        sideLayout.RowCount = 5;
        sideLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 28F));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 212F));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92F));
        sideLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 72F));
        sideLayout.Controls.Add(doorsTitle, 0, 0);
        sideLayout.Controls.Add(doorList, 0, 1);
        sideLayout.Controls.Add(propertyPanel, 0, 2);
        sideLayout.Controls.Add(hintLabel, 0, 3);
        sideLayout.Controls.Add(statusLabel, 0, 4);
        doorsTitle.Dock = DockStyle.Fill;
        doorsTitle.Text = "计数线列表（点击可编辑）";
        doorsTitle.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        doorsTitle.TextAlign = ContentAlignment.MiddleLeft;
        doorList.Dock = DockStyle.Fill;
        doorList.IntegralHeight = false;
        propertyPanel.Dock = DockStyle.Fill;
        propertyPanel.ColumnCount = 2;
        propertyPanel.RowCount = 7;
        propertyPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 82F));
        propertyPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (int row = 0; row < 7; row++) propertyPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 29F));
        propertyPanel.Controls.Add(nameLabel, 0, 0);
        propertyPanel.Controls.Add(nameBox, 1, 0);
        propertyPanel.Controls.Add(modeLabel, 0, 1);
        propertyPanel.Controls.Add(modeValueLabel, 1, 1);
        propertyPanel.Controls.Add(timeoutLabel, 0, 2);
        propertyPanel.Controls.Add(timeoutBox, 1, 2);
        propertyPanel.Controls.Add(reversedCheck, 0, 3);
        propertyPanel.SetColumnSpan(reversedCheck, 2);
        propertyPanel.Controls.Add(enabledCheck, 0, 4);
        propertyPanel.SetColumnSpan(enabledCheck, 2);
        propertyPanel.Controls.Add(insideAreaLabel, 0, 5);
        propertyPanel.Controls.Add(insideAreaCombo, 1, 5);
        propertyPanel.Controls.Add(outsideAreaLabel, 0, 6);
        propertyPanel.Controls.Add(outsideAreaCombo, 1, 6);
        nameLabel.Text = "名称";
        nameLabel.TextAlign = ContentAlignment.MiddleLeft;
        nameLabel.Dock = DockStyle.Fill;
        nameBox.Dock = DockStyle.Fill;
        modeLabel.Text = "模式";
        modeLabel.TextAlign = ContentAlignment.MiddleLeft;
        modeLabel.Dock = DockStyle.Fill;
        modeValueLabel.Text = "—";
        modeValueLabel.TextAlign = ContentAlignment.MiddleLeft;
        modeValueLabel.Dock = DockStyle.Fill;
        modeValueLabel.ForeColor = UiStyle.Accent;
        timeoutLabel.Text = "超时(ms)";
        timeoutLabel.TextAlign = ContentAlignment.MiddleLeft;
        timeoutLabel.Dock = DockStyle.Fill;
        timeoutBox.Dock = DockStyle.Fill;
        timeoutBox.Minimum = 100;
        timeoutBox.Maximum = 60000;
        timeoutBox.Increment = 500;
        timeoutBox.Value = 5000;
        reversedCheck.Text = "反转进入 / 离开方向";
        reversedCheck.AutoSize = true;
        enabledCheck.Text = "启用该计数线";
        enabledCheck.AutoSize = true;
        insideAreaLabel.Text = "内侧区域";
        insideAreaLabel.TextAlign = ContentAlignment.MiddleLeft;
        insideAreaLabel.Dock = DockStyle.Fill;
        insideAreaCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        insideAreaCombo.Dock = DockStyle.Fill;
        outsideAreaLabel.Text = "外侧区域";
        outsideAreaLabel.TextAlign = ContentAlignment.MiddleLeft;
        outsideAreaLabel.Dock = DockStyle.Fill;
        outsideAreaCombo.DropDownStyle = ComboBoxStyle.DropDownList;
        outsideAreaCombo.Dock = DockStyle.Fill;
        hintLabel.Dock = DockStyle.Fill;
        hintLabel.ForeColor = Color.FromArgb(93, 111, 130);
        hintLabel.Text = "单线：依次单击起点、终点。默认以有向线 A→B 的左侧为进入侧。\r\n双线：先点内侧线两点，再点外侧线两点。默认内→外为离开。\r\n可勾选“反转进入/离开方向”。防抖与重置距离在“系统设置”中调整。";
        statusLabel.Dock = DockStyle.Fill;
        statusLabel.ForeColor = Color.FromArgb(93, 111, 130);
        statusLabel.Text = "就绪：请载入参考帧后绘制单线或双线计数线。";

        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Microsoft YaHei UI", 9.5F);
        Controls.Add(layout);
        layout.ResumeLayout(false);
        toolbar.ResumeLayout(false);
        body.ResumeLayout(false);
        sideLayout.ResumeLayout(false);
        propertyPanel.ResumeLayout(false);
        propertyPanel.PerformLayout();
        ((System.ComponentModel.ISupportInitialize)timeoutBox).EndInit();
        ResumeLayout(false);
    }

    #endregion
}
