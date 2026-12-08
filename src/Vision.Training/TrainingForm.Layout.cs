using Vision.Core.Models;

namespace Vision.Training;

internal sealed partial class TrainingForm
{
    private static readonly Color ACCENT = Color.FromArgb(0, 114, 116);
    private static readonly Color INK = Color.FromArgb(28, 44, 60);
    private static readonly Color SURFACE = Color.FromArgb(240, 245, 249);
    private static readonly Color GRID = Color.FromArgb(214, 224, 234);
    private readonly Label project_name = new() { Dock = DockStyle.Fill, AutoEllipsis = true };
    private readonly Label counts = new()
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleLeft
    };
    private readonly Label status = new() { Dock = DockStyle.Fill, AutoEllipsis = true };
    private readonly ListBox images = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly ListBox classes = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly ListBox boxes = new() { Dock = DockStyle.Fill, IntegralHeight = false };
    private readonly TextBox class_name = new()
    {
        Dock = DockStyle.Fill,
        PlaceholderText = "输入类别名称"
    };
    private readonly ComboBox split = new()
    {
        Dock = DockStyle.Fill,
        DropDownStyle = ComboBoxStyle.DropDownList
    };
    private readonly CheckBox import_validation = new() { Text = "导入到验证集", AutoSize = true };
    private readonly LabelCanvas canvas = new();
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly TabPage annotation_tab = new("图片标注");
    private readonly TabPage training_tab = new("训练与导出");
    private readonly TextBox python = new() { Dock = DockStyle.Fill };
    private readonly NumericUpDown size = Number(320, 1280, 640, 32);
    private readonly NumericUpDown epochs = Number(1, 500, 30);
    private readonly NumericUpDown batch = Number(1, 64, 2);
    private readonly ComboBox device = new()
    {
        Dock = DockStyle.Fill,
        DropDownStyle = ComboBoxStyle.DropDownList
    };
    private readonly TextBox log = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Both,
        WordWrap = false,
        BackColor = Color.FromArgb(24, 35, 49),
        ForeColor = Color.FromArgb(220, 233, 241),
        Font = new Font("Consolas", 10)
    };
    private Button stop = null!;
    private Button model_folder = null!;
    private Button verify_start = null!;
    private Button verify_stop = null!;
    private readonly List<Button> job_buttons = new();
    private readonly TabPage verify_tab = new("模型验证");
    private readonly TextBox verify_model = new() { Dock = DockStyle.Fill, ReadOnly = true };
    private readonly TextBox verify_images = new() { Dock = DockStyle.Fill, ReadOnly = true };
    private readonly DataGridView mapping_grid = new()
    {
        RowHeadersVisible = false,
        AllowUserToAddRows = false,
        AllowUserToDeleteRows = false,
        BackgroundColor = SURFACE,
        GridColor = GRID
    };
    private readonly DataGridView results_grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        RowHeadersVisible = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        BackgroundColor = SURFACE,
        GridColor = GRID
    };
    private readonly Label verify_summary = new() { Dock = DockStyle.Fill, AutoEllipsis = true };
    private readonly NumericUpDown verify_confidence = new()
    {
        Dock = DockStyle.Fill,
        DecimalPlaces = 2,
        Minimum = 0.01m,
        Maximum = 1,
        Value = (decimal)InspectionRecipe.DEFAULT_MODEL_CONFIDENCE,
        Increment = 0.05m
    };
    private readonly CheckBox save_results = new()
    {
        Text = "保存标注结果图",
        Checked = true,
        AutoSize = true
    };

    private void BuildLayout()
    {
        Text = "VisionStation · 标注与训练";
        Font = new Font("Microsoft YaHei UI", 9);
        MinimumSize = new Size(1060, 720);
        ClientSize = new Size(1300, 790);
        StartPosition = FormStartPosition.CenterScreen;
        ForeColor = INK;
        BackColor = SURFACE;
        KeyPreview = true;

        TableLayoutPanel root = Grid(1, 3);
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        root.Padding = new Padding(12, 8, 12, 4);
        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(tabs, 0, 1);
        root.Controls.Add(status, 0, 2);
        status.TextAlign = ContentAlignment.MiddleLeft;
        annotation_tab.BackColor = SURFACE;
        training_tab.BackColor = SURFACE;
        verify_tab.BackColor = SURFACE;
        annotation_tab.Controls.Add(BuildAnnotation());
        training_tab.Controls.Add(BuildTraining());
        verify_tab.Controls.Add(BuildVerification());
        tabs.TabPages.AddRange([annotation_tab, training_tab, verify_tab]);
        Controls.Add(root);
    }

    private Control BuildHeader()
    {
        TableLayoutPanel header = Grid(2, 1);
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.Controls.Add(Button("新建 / 打开项目", OpenProject, true), 0, 0);
        project_name.TextAlign = ContentAlignment.MiddleLeft;
        project_name.Font = new Font(Font, FontStyle.Bold);
        project_name.Padding = new Padding(8, 0, 0, 0);
        header.Controls.Add(project_name, 1, 0);
        return header;
    }

    private Control BuildAnnotation()
    {
        TableLayoutPanel page = Grid(1, 2);
        page.Padding = new Padding(6, 8, 6, 4);
        page.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        page.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        page.Controls.Add(BuildAnnotationActions(), 0, 0);

        TableLayoutPanel body = Grid(3, 1);
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 250));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 235));
        body.Controls.Add(BuildImageList(), 0, 0);
        body.Controls.Add(canvas, 1, 0);
        body.Controls.Add(BuildLabelsPanel(), 2, 0);
        page.Controls.Add(body, 0, 1);
        return page;
    }

    private Control BuildAnnotationActions()
    {
        FlowLayoutPanel actions = Actions();
        actions.Controls.Add(Button("导入图片", ImportFiles));
        actions.Controls.Add(Button("导入文件夹", ImportFolder));
        import_validation.Margin = new Padding(3, 9, 9, 0);
        actions.Controls.Add(import_validation);
        actions.Controls.Add(Button("上一张", () => MoveImage(-1)));
        actions.Controls.Add(Button("下一张", () => MoveImage(1)));
        actions.Controls.Add(Button("复制上一张的框", CopyPreviousBoxes));
        actions.Controls.Add(Button("确认并下一张", () => Confirm(false), true));
        actions.Controls.Add(Button("无目标并下一张", () => Confirm(true)));
        return actions;
    }

    private Control BuildImageList()
    {
        TableLayoutPanel panel = Grid(1, 3);
        panel.Padding = new Padding(0, 0, 6, 0);
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        panel.Controls.Add(Title("样图"), 0, 0);
        panel.Controls.Add(images, 0, 1);
        panel.Controls.Add(counts, 0, 2);
        return panel;
    }

    private Control BuildLabelsPanel()
    {
        TableLayoutPanel panel = Grid(1, 9);
        panel.Padding = new Padding(6, 0, 0, 0);
        foreach (int height in new[] { 27, 0, 32, 43, 27, 0, 70, 26, 32 })
            panel.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent, 50)
                : new RowStyle(SizeType.Absolute, height));
        FlowLayoutPanel class_actions = Actions();
        class_actions.Controls.Add(Button("添加", () => ChangeClass(false)));
        class_actions.Controls.Add(Button("改名", () => ChangeClass(true)));
        FlowLayoutPanel box_actions = Actions();
        box_actions.Controls.Add(Button("删除框", DeleteBox));
        box_actions.Controls.Add(Button("改成当前类别", ChangeBoxClass));
        panel.Controls.Add(Title("检测类别"), 0, 0);
        panel.Controls.Add(classes, 0, 1);
        panel.Controls.Add(class_name, 0, 2);
        panel.Controls.Add(class_actions, 0, 3);
        panel.Controls.Add(Title("当前图片的框"), 0, 4);
        panel.Controls.Add(boxes, 0, 5);
        panel.Controls.Add(box_actions, 0, 6);
        panel.Controls.Add(Title("样本用途"), 0, 7);
        panel.Controls.Add(split, 0, 8);
        split.Items.AddRange(["训练集", "验证集"]);
        return panel;
    }

    private Control BuildTraining()
    {
        TableLayoutPanel body = Grid(2, 1);
        body.Padding = new Padding(10);
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 344));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.Controls.Add(BuildTrainingSettings(), 0, 0);
        TableLayoutPanel logs = Grid(1, 2);
        logs.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        logs.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        logs.Controls.Add(Title("训练日志"), 0, 0);
        logs.Controls.Add(log, 0, 1);
        body.Controls.Add(logs, 1, 0);
        return body;
    }

    private Control BuildTrainingSettings()
    {
        FlowLayoutPanel controls = Actions();
        controls.FlowDirection = FlowDirection.TopDown;
        controls.WrapContents = false;
        controls.Padding = new Padding(0, 0, 9, 0);
        controls.Controls.Add(Title("Python 解释器"));
        python.Width = 324;
        controls.Controls.Add(python);
        FlowLayoutPanel tools = Actions();
        tools.Dock = DockStyle.None;
        tools.AutoSize = true;
        tools.Controls.Add(JobButton("选择 Python", SelectPython));
        tools.Controls.Add(JobButton("安装训练依赖", () => _ = PrepareTrainingAsync()));
        controls.Controls.Add(tools);
        controls.Controls.Add(SettingRow("输入尺寸", size));
        controls.Controls.Add(SettingRow("训练轮数", epochs));
        controls.Controls.Add(SettingRow("批大小", batch));
        device.Items.AddRange(["CPU", "NVIDIA GPU"]);
        device.SelectedIndex = 0;
        controls.Controls.Add(SettingRow("计算设备", device));
        controls.Controls.Add(JobButton("导出 YOLO 数据集", () => _ = ExportAsync()));
        controls.Controls.Add(JobButton("开始训练并导出 ONNX", () => _ = TrainAsync(), true));
        stop = Button("停止", () => operation?.Cancel());
        model_folder = Button("打开模型目录", OpenModelFolder);
        controls.Controls.Add(stop);
        controls.Controls.Add(model_folder);
        return controls;
    }

    private Control BuildVerification()
    {
        TableLayoutPanel body = Grid(2, 1);
        body.Padding = new Padding(10);
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 344));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        body.Controls.Add(BuildVerificationSettings(), 0, 0);
        TableLayoutPanel results = Grid(1, 3);
        results.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        results.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        results.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        results.Controls.Add(Title("逐张判定结果"), 0, 0);
        results.Controls.Add(results_grid, 0, 1);
        results.Controls.Add(verify_summary, 0, 2);
        results_grid.Columns.Add("image", "图片");
        results_grid.Columns.Add("verdict", "判定");
        results_grid.Columns.Add("reason", "原因");
        results_grid.Columns.Add("message", "说明");
        results_grid.Columns["verdict"].FillWeight = 40;
        results_grid.Columns["reason"].FillWeight = 80;
        results_grid.Columns["message"].FillWeight = 220;
        body.Controls.Add(results, 1, 0);
        return body;
    }

    private Control BuildVerificationSettings()
    {
        FlowLayoutPanel controls = Actions();
        controls.FlowDirection = FlowDirection.TopDown;
        controls.WrapContents = false;
        controls.Padding = new Padding(0, 0, 9, 0);
        controls.Controls.Add(Title("训练模型"));
        verify_model.Width = 324;
        controls.Controls.Add(verify_model);
        FlowLayoutPanel model_tools = Actions();
        model_tools.Dock = DockStyle.None;
        model_tools.AutoSize = true;
        model_tools.Controls.Add(JobButton("选择 ONNX 模型", () => RunSafe(SelectModel)));
        model_tools.Controls.Add(JobButton("用最新训练模型", () => RunSafe(UseLatestModel)));
        controls.Controls.Add(model_tools);
        controls.Controls.Add(Title("类别映射（按 best.json 编号）"));
        ConfigureMappingGrid();
        controls.Controls.Add(mapping_grid);
        controls.Controls.Add(Title("图片目录"));
        verify_images.Width = 324;
        controls.Controls.Add(verify_images);
        FlowLayoutPanel image_tools = Actions();
        image_tools.Dock = DockStyle.None;
        image_tools.AutoSize = true;
        image_tools.Controls.Add(JobButton("选择图片目录", () => RunSafe(SelectImagesDirectory)));
        image_tools.Controls.Add(JobButton("用当前项目图片", () => RunSafe(UseProjectImages)));
        controls.Controls.Add(image_tools);
        controls.Controls.Add(SettingRow("置信度阈值", verify_confidence));
        controls.Controls.Add(save_results);
        verify_start = JobButton("开始验证", () => _ = StartVerificationAsync(), true);
        controls.Controls.Add(verify_start);
        verify_stop = Button("停止", () => operation?.Cancel());
        controls.Controls.Add(verify_stop);
        return controls;
    }

    private void ConfigureMappingGrid()
    {
        mapping_grid.Dock = DockStyle.None;
        mapping_grid.Size = new Size(324, 160);
        mapping_grid.Columns.Add("class_name", "类别");
        mapping_grid.Columns.Add(new DataGridViewComboBoxColumn
        {
            HeaderText = "判定",
            DataSource = new[] { "OK", "NG", "IGNORE" }
        });
        mapping_grid.Columns[0].ReadOnly = true;
        mapping_grid.Columns[0].Width = 198;
        mapping_grid.Columns[1].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
    }

    private Button JobButton(string text, Action action, bool is_primary = false)
    {
        Button button = Button(text, action, is_primary);
        job_buttons.Add(button);
        return button;
    }

    private static TableLayoutPanel Grid(int columns, int rows) => new()
    {
        Dock = DockStyle.Fill,
        ColumnCount = columns,
        RowCount = rows,
        Margin = Padding.Empty
    };

    private static FlowLayoutPanel Actions() => new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        Margin = Padding.Empty
    };

    private static Label Title(string text) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = INK,
        Margin = new Padding(1, 5, 0, 3),
        Font = new Font("Microsoft YaHei UI", 9, FontStyle.Bold)
    };

    private static NumericUpDown Number(int min, int max, int value, int step = 1)
    {
        return new NumericUpDown
        {
            Dock = DockStyle.Fill,
            Minimum = min,
            Maximum = max,
            Value = value,
            Increment = step
        };
    }

    private static Control SettingRow(string label, Control input)
    {
        TableLayoutPanel row = Grid(2, 1);
        row.Dock = DockStyle.None;
        row.Size = new Size(324, 36);
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
        row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        row.Controls.Add(Title(label), 0, 0);
        row.Controls.Add(input, 1, 0);
        return row;
    }

    private static Button Button(string text, Action run, bool is_primary = false)
    {
        Button button = new()
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(74, 34),
            Padding = new Padding(6, 1, 6, 1),
            FlatStyle = FlatStyle.Flat,
            BackColor = is_primary ? ACCENT : Color.White,
            ForeColor = is_primary ? Color.White : INK,
            Margin = new Padding(2, 2, 5, 4),
            UseVisualStyleBackColor = false
        };
        button.FlatAppearance.BorderColor = is_primary ? ACCENT : Color.FromArgb(204, 214, 226);
        button.Click += (_, _) => run();
        return button;
    }
}
