using System.Diagnostics;

namespace BubuSkinEditor;

internal sealed class EditorForm : Form
{
    private static readonly Color Ink = Color.FromArgb(27, 38, 58);
    private static readonly Color Muted = Color.FromArgb(82, 99, 124);
    private static readonly Color Border = Color.FromArgb(211, 221, 234);
    private static readonly Color Canvas = Color.FromArgb(246, 248, 252);
    private static readonly Color Accent = Color.FromArgb(30, 75, 170);
    private static readonly Color ErrorInk = Color.FromArgb(157, 38, 47);
    private static readonly Color PendingInk = Color.FromArgb(128, 76, 9);
    private static readonly Color ConfirmedInk = Color.FromArgb(15, 106, 81);
    private static readonly CharacterProfile Other = new("", "其他原版角色", []);

    private readonly List<AtlasRow> _rows = [];
    private readonly TextBox _name = new() { PlaceholderText = "例如 怪盗凛 · 深蓝礼服" };
    private readonly TextBox _id = new() { PlaceholderText = "添加 PNG 后自动生成，可修改" };
    private readonly ComboBox _role = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly TextBox _otherId = new() { PlaceholderText = "角色 ID，例如 rin-bunny" };
    private readonly TextBox _otherName = new() { PlaceholderText = "显示名称，例如 兔女郎凛" };
    private readonly ComboBox _target = new() { DropDownStyle = ComboBoxStyle.DropDown, AutoCompleteMode = AutoCompleteMode.SuggestAppend,
        AutoCompleteSource = AutoCompleteSource.ListItems };
    private readonly DataGridView _grid = new();
    private readonly Label _notice = MakeLabel("");
    private readonly Label _referenceInfo = MakeLabel("");
    private readonly ToolTip _tooltips = new();
    private readonly Panel _otherFields = new() { Dock = DockStyle.Fill, Margin = Padding.Empty };
    private readonly Button _reference = MakeButton("对照原图…");
    private readonly Button _replace = MakeButton("更换 PNG…");
    private readonly Button _remove = MakeButton("移除");
    private SkinDocument? _imported;
    private bool _updating;

    private CharacterProfile? Profile => _role.SelectedItem as CharacterProfile;
    private string Character => Profile == Other ? _otherId.Text.Trim() : Profile?.Id ?? "";
    private AtlasRow? Selected => _grid.CurrentRow?.Tag as AtlasRow;

    internal EditorForm()
    {
        Text = "Muse Dash Custom Skins · skin.json 编辑器";
        Font = new Font("Microsoft YaHei UI", 10);
        Icon = SystemIcons.Application;
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(850, 640);
        ClientSize = new Size(1000, 710);
        BackColor = Canvas;
        ForeColor = Ink;
        AllowDrop = true;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(BuildHeader());
        layout.Controls.Add(BuildIdentity());
        layout.Controls.Add(BuildAtlasGrid());
        layout.Controls.Add(BuildAtlasEditor());
        layout.Controls.Add(BuildFooter());
        Controls.Add(layout);
        EnableFileDrop(this);
        EnableFileDrop(_grid);

        _role.Items.AddRange([.. BuiltInCharacters.All, Other]);
        _role.SelectedIndexChanged += (_, _) => ChangeRole();
        _otherId.TextChanged += (_, _) => UpdateGrid();
        _grid.SelectionChanged += (_, _) => ShowSelected();
        _target.TextChanged += (_, _) =>
        {
            if (_updating || Selected is not { } row) return;
            row.Target = _target.Text;
            UpdateGrid();
        };
        _reference.Click += (_, _) => ChooseReference();
        _replace.Click += (_, _) => ReplacePng();
        _remove.Click += (_, _) => RemoveSelected();
        ShowSelected();
        UpdateGrid();
    }

    private Control BuildHeader()
    {
        var header = new TableLayoutPanel { ColumnCount = 2, RowCount = 2, Dock = DockStyle.Fill,
            Margin = Padding.Empty, Padding = new Padding(24, 14, 24, 12), BackColor = Color.FromArgb(21, 34, 62) };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var title = MakeLabel("Muse Dash Custom Skins · skin.json 编辑器", 21, Color.White, bold: true);
        var description = MakeLabel("选角色、加入 PNG、对应原版贴图，再导出。适用于 Muse Dash Custom Skins 1.6.5。", 10, Color.FromArgb(204, 220, 246));
        var open = MakeButton("打开 skin.json…", primary: true);
        open.Anchor = AnchorStyles.Right;
        open.Click += (_, _) => OpenManifest();
        header.Controls.Add(title, 0, 0);
        header.Controls.Add(description, 0, 1);
        header.Controls.Add(open, 1, 0);
        header.SetRowSpan(open, 2);
        return header;
    }

    private Control BuildIdentity()
    {
        var identity = new TableLayoutPanel { ColumnCount = 3, RowCount = 3, Dock = DockStyle.Fill,
            AutoSize = true, Margin = new Padding(24, 16, 24, 9), Padding = Padding.Empty };
        foreach (int width in new[] { 34, 33, 33 })
            identity.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, width));
        identity.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        identity.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        identity.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        identity.Controls.Add(MakeLabel("皮肤名称", bold: true), 0, 0);
        identity.Controls.Add(MakeLabel("皮肤 ID", bold: true), 1, 0);
        identity.Controls.Add(MakeLabel("原版角色", bold: true), 2, 0);
        foreach (Control input in new Control[] { _name, _id, _role })
        {
            input.Dock = DockStyle.Fill;
            input.Margin = new Padding(0, 4, 12, 4);
        }
        identity.Controls.Add(_name, 0, 1);
        identity.Controls.Add(_id, 1, 1);
        identity.Controls.Add(_role, 2, 1);

        var fields = new TableLayoutPanel { ColumnCount = 2, Dock = DockStyle.Fill, Margin = Padding.Empty };
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _otherId.Dock = _otherName.Dock = DockStyle.Fill;
        _otherId.Margin = _otherName.Margin = new Padding(0, 8, 12, 2);
        fields.Controls.Add(_otherId);
        fields.Controls.Add(_otherName);
        _otherFields.Controls.Add(fields);
        identity.Controls.Add(_otherFields, 0, 2);
        identity.SetColumnSpan(_otherFields, 3);
        _tooltips.SetToolTip(_id, "同一角色下唯一。更新同一套皮肤时保留 ID。");
        _tooltips.SetToolTip(_otherId, "给预设表以外的原版角色使用稳定的 ID。");
        return identity;
    }

    private Control BuildAtlasGrid()
    {
        var panel = new TableLayoutPanel { ColumnCount = 1, RowCount = 2, Dock = DockStyle.Fill,
            Margin = new Padding(24, 3, 24, 0) };
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var actions = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false,
            Margin = Padding.Empty, Padding = new Padding(0, 0, 0, 6) };
        var add = MakeButton("添加 PNG…", primary: true);
        add.Click += (_, _) => ChoosePngs();
        actions.Controls.AddRange([add, _replace, _remove, MakeLabel("支持拖入 PNG，可加入战斗、大厅等多张图集。", color: Muted)]);

        _grid.Dock = DockStyle.Fill;
        _grid.Margin = Padding.Empty;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.ReadOnly = true;
        _grid.MultiSelect = false;
        _grid.RowHeadersVisible = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _grid.BackgroundColor = Color.White;
        _grid.BorderStyle = BorderStyle.FixedSingle;
        _grid.GridColor = Border;
        _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _grid.EnableHeadersVisualStyles = false;
        _grid.ColumnHeadersHeight = 36;
        _grid.RowTemplate.Height = 37;
        _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(232, 239, 250);
        _grid.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
        _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);
        _grid.DefaultCellStyle = new DataGridViewCellStyle { ForeColor = Ink, BackColor = Color.White,
            SelectionBackColor = Color.FromArgb(222, 232, 252), SelectionForeColor = Ink, Padding = new Padding(8, 0, 0, 0) };
        _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 251, 254);
        foreach (var (label, width) in new[] { ("改好的 PNG", 32f), ("原版贴图名", 28f), ("PNG 尺寸", 14f), ("检查状态", 26f) })
            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = label, FillWeight = width, SortMode = DataGridViewColumnSortMode.NotSortable });
        panel.Controls.Add(actions);
        panel.Controls.Add(_grid);
        return panel;
    }

    private Control BuildAtlasEditor()
    {
        var panel = new TableLayoutPanel { ColumnCount = 1, RowCount = 2, AutoSize = true, Dock = DockStyle.Fill,
            Margin = new Padding(24, 10, 24, 7) };
        var selected = new TableLayoutPanel { ColumnCount = 3, Dock = DockStyle.Fill, AutoSize = true,
            Margin = Padding.Empty };
        selected.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        selected.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        selected.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var label = MakeLabel("选中行的原版贴图名", bold: true);
        label.Anchor = AnchorStyles.Left;
        _target.Dock = DockStyle.Fill;
        _target.Margin = new Padding(12, 4, 12, 2);
        _reference.Margin = Padding.Empty;
        selected.Controls.Add(label, 0, 0);
        selected.Controls.Add(_target, 1, 0);
        selected.Controls.Add(_reference, 2, 0);
        _referenceInfo.Margin = new Padding(0, 5, 0, 0);
        _referenceInfo.ForeColor = Muted;
        panel.Controls.Add(selected);
        panel.Controls.Add(_referenceInfo);
        return panel;
    }

    private Control BuildFooter()
    {
        var panel = new TableLayoutPanel { ColumnCount = 1, RowCount = 2, AutoSize = true, Dock = DockStyle.Fill,
            Margin = Padding.Empty, Padding = new Padding(24, 10, 24, 15), BackColor = Color.FromArgb(232, 239, 250) };
        _notice.Margin = new Padding(0, 0, 0, 8);
        panel.Controls.Add(_notice, 0, 0);
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        var preview = MakeButton("预览 JSON");
        var save = MakeButton("只保存 skin.json");
        var export = MakeButton("导出完整皮肤文件夹…", primary: true);
        preview.Click += (_, _) => Preview();
        save.Click += (_, _) => SaveManifest();
        export.Click += (_, _) => ExportFolder();
        buttons.Controls.AddRange([export, save, preview]);
        panel.Controls.Add(buttons, 0, 1);
        return panel;
    }

    private void ChangeRole()
    {
        var identity = (TableLayoutPanel)_otherFields.Parent!;
        identity.RowStyles[2].Height = Profile == Other ? 41 : 0;
        if (!_updating && Profile is { } known && known != Other)
            foreach (AtlasRow row in _rows.Where(row => row.Target.Length == 0))
                row.Target = MatchName(known, row.Artwork.Name);
        ShowSelected();
        UpdateGrid();
    }

    private static string MatchName(CharacterProfile? profile, string file) =>
        profile?.Targets.FirstOrDefault(atlas => atlas.Name.Equals(Path.GetFileNameWithoutExtension(file),
            StringComparison.OrdinalIgnoreCase))?.Name ?? "";

    private void ChoosePngs()
    {
        using var dialog = PngDialog("加入改好的图集", multiselect: true);
        if (dialog.ShowDialog(this) == DialogResult.OK) AddPngs(dialog.FileNames);
    }

    private void AddPngs(IEnumerable<string> files)
    {
        var rejected = new List<string>();
        foreach (string file in files)
        {
            try
            {
                var image = PngFile.Read(file);
                _rows.Add(new AtlasRow(image, MatchName(Profile, image.Name)));
            }
            catch (Exception ex) { rejected.Add($"{Path.GetFileName(file)}　{ex.Message}"); }
        }
        if (_id.Text.Length == 0 && _rows.Count > 0)
        {
            string stem = Path.GetFileNameWithoutExtension(_rows[0].Artwork.Name).ToLowerInvariant();
            stem = new string(stem.Select(ch => ch is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_' ? ch : '-')
                .Take(40).ToArray()).Trim('-', '_');
            string suffix = Guid.NewGuid().ToString("N")[..6];
            _id.Text = $"{(stem.Length == 0 ? "skin" : stem)}-{suffix}";
        }
        RenderGrid(Math.Max(0, _rows.Count - 1));
        if (rejected.Count > 0)
            ShowWarning("以下文件未加入", string.Join(Environment.NewLine, rejected));
    }

    private void ChooseReference()
    {
        if (Selected is not { } row) return;
        using var dialog = PngDialog("选择对应的原版 PNG");
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        RunFileAction(() =>
        {
            row.Reference = PngFile.Read(dialog.FileName);
            if (row.Target.Trim().Length == 0)
                row.Target = Path.GetFileNameWithoutExtension(row.Reference.Name);
            ShowSelected();
            UpdateGrid();
        });
    }

    private void ReplacePng()
    {
        if (Selected is not { } row) return;
        using var dialog = PngDialog("选择替换用的 PNG");
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        RunFileAction(() =>
        {
            row.Artwork = PngFile.Read(dialog.FileName);
            if (row.Target.Length == 0) row.Target = MatchName(Profile, row.Artwork.Name);
            RenderGrid(_rows.IndexOf(row));
        });
    }

    private void RemoveSelected()
    {
        if (Selected is not { } row) return;
        int index = _rows.IndexOf(row);
        _rows.RemoveAt(index);
        RenderGrid(Math.Min(index, _rows.Count - 1));
    }

    private void RenderGrid(int selectedIndex)
    {
        _updating = true;
        _grid.Rows.Clear();
        foreach (AtlasRow row in _rows)
            _grid.Rows[_grid.Rows.Add()].Tag = row;
        if (selectedIndex >= 0 && selectedIndex < _grid.Rows.Count)
            _grid.CurrentCell = _grid.Rows[selectedIndex].Cells[0];
        _updating = false;
        UpdateGrid();
        ShowSelected();
    }

    private void ShowSelected()
    {
        if (_updating) return;
        _updating = true;
        AtlasRow? row = Selected;
        _target.Items.Clear();
        if (Profile is { } known)
            _target.Items.AddRange(known.Targets.Select(atlas => atlas.Name).ToArray());
        _target.Enabled = _reference.Enabled = _replace.Enabled = _remove.Enabled = row != null;
        _target.Text = row?.Target ?? "";
        _referenceInfo.Text = row?.Reference is { } image
            ? $"原图参考  {image.Name}   {ManifestRules.FormatSize(image.Size)}"
            : "从下拉列表选择已知贴图，或直接输入原版贴图名。原图可用于比对尺寸。";
        _updating = false;
    }

    private void UpdateGrid()
    {
        int errors = 0;
        int unverified = 0;
        foreach (DataGridViewRow gridRow in _grid.Rows)
        {
            var row = (AtlasRow)gridRow.Tag!;
            var result = ManifestRules.Describe(row, Character, _rows);
            var cells = gridRow.Cells;
            cells[0].Value = row.Artwork.Name;
            cells[0].ToolTipText = row.Artwork.Path;
            cells[1].Value = row.Target;
            cells[2].Value = row.Artwork.Size.IsEmpty ? "—" : ManifestRules.FormatSize(row.Artwork.Size);
            cells[3].Value = result.Text;
            cells[3].ToolTipText = result.Text;
            cells[3].Style.ForeColor = result.Level switch
            {
                ValidationLevel.Error => ErrorInk,
                ValidationLevel.Unverified => PendingInk,
                _ => ConfirmedInk
            };
            if (result.Level == ValidationLevel.Error) errors++;
            if (result.Level == ValidationLevel.Unverified) unverified++;
        }
        _notice.Text = _rows.Count == 0 ? "先添加制作完成的 PNG 图集。"
            : $"{_rows.Count} 张图集    ·    {errors} 项待修正    ·    {unverified} 项待自行核对";
        _notice.ForeColor = errors > 0 ? ErrorInk : unverified > 0 ? PendingInk : Ink;
    }

    private SkinExport? BuildExport()
    {
        string name = _name.Text.Trim();
        string id = _id.Text.Trim();
        string charName = _otherName.Text.Trim();
        List<string> problems = [];
        if (name.Length == 0) problems.Add("填写皮肤名称。");
        if (!ManifestRules.IsId(id) || id == "preset") problems.Add("皮肤 ID 使用 1–64 位小写字母、数字、短横线或下划线，preset 为保留值。");
        if (Profile == null) problems.Add("选择原版角色。");
        if (Profile == Other)
        {
            if (!ManifestRules.IsId(Character)) problems.Add("填写有效的角色 ID。");
            if (BuiltInCharacters.All.Any(profile => profile.Id == Character)) problems.Add("这个角色 ID 已内置，请从列表选择对应角色。");
            if (charName.Length == 0) problems.Add("填写角色显示名称。");
        }
        if (_rows.Count == 0) problems.Add("添加至少一张 PNG。");
        foreach (AtlasRow row in _rows)
        {
            try
            {
                row.Artwork = PngFile.Read(row.Artwork.Path);
                if (row.Reference is { } image) row.Reference = PngFile.Read(image.Path);
            }
            catch (Exception ex) { problems.Add($"{row.Artwork.Name}　{ex.Message}"); }
            RowValidation status = ManifestRules.Describe(row, Character, _rows);
            if (status.Level == ValidationLevel.Error) problems.Add($"{row.Artwork.Name}　{status.Text}");
        }
        UpdateGrid();
        if (problems.Count > 0)
        {
            ShowWarning("请先修正以下项目", string.Join(Environment.NewLine, problems.Take(10)) +
                (problems.Count > 10 ? $"\n另有 {problems.Count - 10} 项待修正。" : ""));
            return null;
        }
        return SkinExport.Prepare(new SkinDocument(id, name, Character, Profile == Other ? charName : _imported?.CharacterName, [])
            { Extra = _imported?.Extra }, _rows);
    }

    private void OpenManifest()
    {
        using var dialog = new OpenFileDialog { Filter = "皮肤说明 (skin.json)|skin.json|JSON 文件 (*.json)|*.json", Title = "打开现有皮肤说明" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        if ((_rows.Count > 0 || _name.Text.Length > 0) && MessageBox.Show(this, "打开后会替换编辑器中的当前内容。继续？",
            Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
        OpenManifestFile(dialog.FileName);
    }

    internal void OpenManifestFile(string file)
    {
        RunFileAction(() =>
        {
            string manifestPath = Path.GetFullPath(file);
            SkinDocument document = SkinDocument.Read(manifestPath);
            string folder = Path.GetDirectoryName(manifestPath)!;
            var loaded = new List<AtlasRow>();
            foreach (var (target, file) in document.Textures)
            {
                string path = Path.Combine(folder, file);
                PngFile image;
                try { image = PngFile.Read(path); }
                catch { image = new PngFile(path, Size.Empty); }
                loaded.Add(new AtlasRow(image, target));
            }
            _rows.Clear();
            _rows.AddRange(loaded);
            _imported = document;
            _name.Text = document.Name;
            _id.Text = document.Id;
            _otherId.Text = document.Character;
            _otherName.Text = document.CharacterName ?? "";
            _updating = true;
            _role.SelectedItem = BuiltInCharacters.All.FirstOrDefault(profile => profile.Id == document.Character) ?? Other;
            _updating = false;
            RenderGrid(0);
        });
    }

    private void Preview()
    {
        if (BuildExport() is not { } export) return;
        using var dialog = new Form { Text = "skin.json 预览", StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(640, 455), MinimumSize = new Size(450, 330), Font = Font, BackColor = Canvas };
        var preview = new TextBox { Text = export.Json, Dock = DockStyle.Fill, ReadOnly = true,
            Multiline = true, ScrollBars = ScrollBars.Both, WordWrap = false, Font = new Font("Consolas", 11) };
        var copy = MakeButton("复制 JSON", primary: true);
        copy.Click += (_, _) => RunFileAction(() => Clipboard.SetText(export.Json));
        var close = MakeButton("关闭");
        close.DialogResult = DialogResult.Cancel;
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(8, 5, 0, 0) };
        bar.Controls.AddRange([copy, close]);
        dialog.Controls.Add(preview);
        dialog.Controls.Add(bar);
        dialog.CancelButton = close;
        dialog.ShowDialog(this);
    }

    private void SaveManifest()
    {
        if (BuildExport() is not { } export) return;
        string folder = Path.GetDirectoryName(_rows[0].Artwork.Path)!;
        if (!export.CanSaveManifestTo(folder))
        {
            ShowWarning("PNG 分布在多个目录", "使用「导出完整皮肤文件夹」把需要的 PNG 和 skin.json 一起归到同一个目录。");
            return;
        }
        string path = Path.Combine(folder, "skin.json");
        bool overwrite = File.Exists(path);
        string question = overwrite ? $"替换此文件？\n{path}" : $"将 skin.json 保存到 PNG 所在的目录？\n{path}";
        if (MessageBox.Show(this, question, Text, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
        RunFileAction(() =>
        {
            export.SaveManifest(folder, overwrite);
            ShowResult(folder, "skin.json 已保存");
        });
    }

    private void ExportFolder()
    {
        if (BuildExport() is not { } export) return;
        using var dialog = new FolderBrowserDialog
        {
            Description = $"选择保存位置。将创建 {export.Document.Character}--{export.Document.Id} 子目录。",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
            InitialDirectory = Path.GetDirectoryName(_rows[0].Artwork.Path)!
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        RunFileAction(() => ShowResult(export.ExportFolder(dialog.SelectedPath), "皮肤文件夹已导出"));
    }

    private void ShowResult(string folder, string headline)
    {
        if (MessageBox.Show(this, $"{headline}\n\n{folder}\n\n打开文件夹？",
            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
    }

    private void RunFileAction(Action action)
    {
        try { action(); }
        catch (Exception ex) { ShowWarning("操作未完成", ex.Message); }
    }

    private void ShowWarning(string title, string message) =>
        MessageBox.Show(this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);

    private void EnableFileDrop(Control control)
    {
        control.AllowDrop = true;
        control.DragEnter += (_, e) => e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true
            ? DragDropEffects.Copy : DragDropEffects.None;
        control.DragDrop += (_, e) =>
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] files) AddPngs(files);
        };
    }

    private static OpenFileDialog PngDialog(string title, bool multiselect = false) => new()
    {
        Title = title, Filter = "PNG 图集 (*.png)|*.png", Multiselect = multiselect, CheckFileExists = true
    };

    private static Label MakeLabel(string value, float size = 10, Color? color = null, bool bold = false) => new()
    {
        Text = value, AutoSize = true, ForeColor = color ?? Ink,
        Font = new Font("Microsoft YaHei UI", size, bold ? FontStyle.Bold : FontStyle.Regular),
        Margin = new Padding(0, 5, 10, 2), Anchor = AnchorStyles.Left
    };

    private static Button MakeButton(string value, bool primary = false)
    {
        var button = new Button { Text = value, AutoSize = true, MinimumSize = new Size(66, 33),
            Padding = new Padding(9, 2, 9, 2), Margin = new Padding(0, 0, 8, 0),
            FlatStyle = FlatStyle.Flat, ForeColor = primary ? Color.White : Ink,
            BackColor = primary ? Accent : Color.White, Cursor = Cursors.Hand };
        button.FlatAppearance.BorderColor = primary ? Accent : Border;
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(22, 59, 143) : Color.FromArgb(238, 244, 255);
        return button;
    }
}
