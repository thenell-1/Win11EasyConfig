using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Win11EasyConfig.App.Controls;
using Win11EasyConfig.Core.Abstractions;
using Win11EasyConfig.Core.Catalog;
using Win11EasyConfig.Core.Engine;
using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Services;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.App;

public sealed class MainForm : Form
{
    private readonly TweakEngine _engine;
    private readonly ListBox _nav = new();
    private readonly Panel _scroll = new();
    private readonly Panel _cardHost = new();
    private readonly Label _categoryTitle = new();
    private readonly Label _categoryHint = new();
    private readonly Label _statusBar = new();
    private bool _relayouting;
    private Panel? _snapshotHost;
    private ListView? _snapshotList;

    public MainForm()
    {
        var runner = new ShellProcessRunner();
        var context = new TweakContext(new Win32RegistryService(), runner, new ScServiceManager(runner));

        string snapshotDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Win11EasyConfig",
            "snapshots");

        _engine = new TweakEngine(context, new SnapshotStore(snapshotDirectory));

        BuildLayout();
        LoadNavigation();
    }

    private void BuildLayout()
    {
        SuspendLayout();

        Text = "Windows11 轻松设置 · 重构版";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(880, 560);
        ClientSize = new Size(1000, 680);
        BackColor = Color.FromArgb(246, 247, 249);

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            FixedPanel = FixedPanel.Panel1,
            SplitterWidth = 1,
            IsSplitterFixed = true,
            BackColor = Color.FromArgb(232, 232, 232),
        };
        split.Panel1.BackColor = Color.White;

        var brand = new Label
        {
            Text = "Win11 轻松设置",
            Font = new Font("Microsoft YaHei UI", 12F, FontStyle.Bold),
            Dock = DockStyle.Top,
            Height = 52,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(18, 0, 0, 0),
        };

        _nav.Dock = DockStyle.Fill;
        _nav.BorderStyle = BorderStyle.None;
        _nav.IntegralHeight = false;
        _nav.ItemHeight = 34;
        _nav.Font = new Font("Microsoft YaHei UI", 9.5F);
        _nav.DrawMode = DrawMode.OwnerDrawFixed;
        _nav.DrawItem += OnNavDrawItem;
        _nav.SelectedIndexChanged += OnNavSelectionChanged;

        split.Panel1.Controls.Add(_nav);
        split.Panel1.Controls.Add(brand);

        var right = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24, 18, 24, 0),
            BackColor = Color.FromArgb(246, 247, 249),
        };

        _categoryTitle.Dock = DockStyle.Top;
        _categoryTitle.Height = 34;
        _categoryTitle.Font = new Font("Microsoft YaHei UI", 13F, FontStyle.Bold);
        _categoryTitle.ForeColor = Color.FromArgb(28, 28, 28);

        _categoryHint.Dock = DockStyle.Top;
        _categoryHint.Height = 24;
        _categoryHint.Font = new Font("Microsoft YaHei UI", 9F);
        _categoryHint.ForeColor = Color.FromArgb(120, 120, 120);

        _scroll.Dock = DockStyle.Fill;
        _scroll.AutoScroll = true;
        _scroll.BackColor = Color.FromArgb(246, 247, 249);
        _scroll.Resize += (_, _) => RelayoutCards();

        _cardHost.BackColor = Color.FromArgb(246, 247, 249);
        _cardHost.Location = new Point(0, 0);
        _scroll.Controls.Add(_cardHost);

        right.Controls.Add(_scroll);
        right.Controls.Add(_categoryHint);
        right.Controls.Add(_categoryTitle);

        var footer = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = Color.White };

        _statusBar.Dock = DockStyle.Fill;
        _statusBar.TextAlign = ContentAlignment.MiddleLeft;
        _statusBar.Padding = new Padding(14, 0, 0, 0);
        _statusBar.Font = new Font("Microsoft YaHei UI", 9F);
        _statusBar.ForeColor = Color.FromArgb(90, 90, 90);
        _statusBar.Text = "就绪";
        footer.Controls.Add(_statusBar);

        Controls.Add(split);
        Controls.Add(footer);

        Load += (_, _) =>
        {
            try
            {
                split.SplitterDistance = 210;
            }
            catch (InvalidOperationException)
            {
                // 窗口尺寸尚未稳定时忽略，使用默认距离。
            }
        };

        ResumeLayout();
    }

    private void LoadNavigation()
    {
        foreach (TweakCategory category in CatalogRegistry.Categories)
        {
            int count = CatalogRegistry.InCategory(category).Count;
            _nav.Items.Add(new NavItem(category, $"{CatalogRegistry.DisplayName(category)}   ({count})"));
        }

        // 快照与还原：不在 CatalogRegistry 分类体系内，用 null Category 标识。
        int snapshotCount = _engine.Snapshots.ListIds().Count;
        _nav.Items.Add(new NavItem(null, $"快照与还原   ({snapshotCount})"));

        if (_nav.Items.Count > 0)
        {
            _nav.SelectedIndex = 0;
        }
    }

    private void OnNavDrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _nav.Items.Count)
        {
            return;
        }

        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

        using (var background = new SolidBrush(selected ? Color.FromArgb(232, 241, 252) : Color.White))
        {
            e.Graphics.FillRectangle(background, e.Bounds);
        }

        if (selected)
        {
            using var accent = new SolidBrush(Color.FromArgb(0, 120, 212));
            e.Graphics.FillRectangle(accent, new Rectangle(e.Bounds.X, e.Bounds.Y + 7, 3, e.Bounds.Height - 14));
        }

        TextRenderer.DrawText(
            e.Graphics,
            _nav.Items[e.Index]?.ToString(),
            _nav.Font,
            new Rectangle(e.Bounds.X + 18, e.Bounds.Y, e.Bounds.Width - 24, e.Bounds.Height),
            Color.FromArgb(32, 32, 32),
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    private void OnNavSelectionChanged(object? sender, EventArgs e)
    {
        if (_nav.SelectedItem is not NavItem item)
        {
            return;
        }

        if (item.Category is TweakCategory category)
        {
            RenderCategory(category);
        }
        else
        {
            RenderSnapshotPanel();
        }
    }

    private void RenderCategory(TweakCategory category)
    {
        TearDownSnapshotHost();

        _categoryTitle.Text = CatalogRegistry.DisplayName(category);
        _categoryHint.Text = HintFor(category);

        _cardHost.SuspendLayout();

        while (_cardHost.Controls.Count > 0)
        {
            Control stale = _cardHost.Controls[0];
            _cardHost.Controls.RemoveAt(0);
            stale.Dispose();
        }

        foreach (ITweak tweak in CatalogRegistry.InCategory(category))
        {
            var card = new TweakCard(tweak);
            card.ValueChanged += OnCardValueChanged;
            _cardHost.Controls.Add(card);

            // 每个卡片独立异步回读，避免阻塞界面首帧。
            _ = RefreshCardAsync(card);
        }

        _cardHost.ResumeLayout();
        RelayoutCards();
    }

    private void RelayoutCards()
    {
        if (_relayouting)
        {
            return;
        }

        _relayouting = true;

        try
        {
            int width = Math.Max(
                360,
                _scroll.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 10);

            int y = 0;
            _cardHost.SuspendLayout();
            _cardHost.Width = width;

            foreach (Control control in _cardHost.Controls)
            {
                control.Width = width;
                control.Location = new Point(0, y);
                y += control.Height + 10;
            }

            _cardHost.Height = Math.Max(y, 1);
            _cardHost.ResumeLayout();
        }
        finally
        {
            _relayouting = false;
        }
    }

    /// <summary>
    /// 快照面板：列出全部快照（调整项 / 分类 / 快照时间 / 目标数），
    /// 支持还原所选为写入前原值、查看快照原文与刷新。独立于卡片宿主，切回分类时销毁。
    /// </summary>
    private void RenderSnapshotPanel()
    {
        TearDownSnapshotHost();

        _categoryTitle.Text = "快照与还原";
        _categoryHint.Text = "每次写入前留存的原值。选中条目后可一键还原为修改前的系统状态。";

        _cardHost.Visible = false;

        _snapshotHost = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(246, 247, 249),
            Padding = new Padding(0, 4, 0, 8),
        };

        var toolbar = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.FromArgb(246, 247, 249) };

        var restoreButton = new Button
        {
            Text = "还原所选",
            Width = 96,
            Height = 30,
            FlatStyle = FlatStyle.System,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        restoreButton.Click += OnRestoreSelectedSnapshot;

        var viewButton = new Button
        {
            Text = "查看内容",
            Width = 96,
            Height = 30,
            FlatStyle = FlatStyle.System,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        viewButton.Click += OnViewSnapshotContent;

        var refreshButton = new Button
        {
            Text = "刷新",
            Width = 72,
            Height = 30,
            FlatStyle = FlatStyle.System,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };
        refreshButton.Click += (_, _) => RefreshSnapshotList();

        toolbar.Controls.Add(restoreButton);
        toolbar.Controls.Add(viewButton);
        toolbar.Controls.Add(refreshButton);
        toolbar.Resize += (_, _) =>
        {
            restoreButton.Location = new Point(toolbar.Width - restoreButton.Width, 6);
            viewButton.Location = new Point(restoreButton.Left - viewButton.Width - 8, 6);
            refreshButton.Location = new Point(viewButton.Left - refreshButton.Width - 8, 6);
        };

        _snapshotList = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            HideSelection = false,
            BorderStyle = BorderStyle.None,
            Font = new Font("Microsoft YaHei UI", 9F),
        };
        _snapshotList.Columns.Add("调整项", 300);
        _snapshotList.Columns.Add("分类", 120);
        _snapshotList.Columns.Add("快照时间", 150);
        _snapshotList.Columns.Add("目标数", 70, HorizontalAlignment.Right);
        _snapshotList.Columns.Add("ID", 210);
        _snapshotList.DoubleClick += OnViewSnapshotContent;

        _snapshotHost.Controls.Add(_snapshotList);
        _snapshotHost.Controls.Add(toolbar);
        _scroll.Controls.Add(_snapshotHost);
        _snapshotHost.BringToFront();

        RefreshSnapshotList();
    }

    private void TearDownSnapshotHost()
    {
        _cardHost.Visible = true;

        if (_snapshotHost is null)
        {
            return;
        }

        _scroll.Controls.Remove(_snapshotHost);
        _snapshotHost.Dispose();
        _snapshotHost = null;
        _snapshotList = null;
    }

    private void RefreshSnapshotList()
    {
        if (_snapshotList is null)
        {
            return;
        }

        _snapshotList.BeginUpdate();
        _snapshotList.Items.Clear();

        foreach (string tweakId in _engine.Snapshots.ListIds())
        {
            ITweak? tweak = CatalogRegistry.All.FirstOrDefault(item => item.Id == tweakId);
            IReadOnlyList<SnapshotEntry> entries;
            DateTime written = File.GetLastWriteTime(
                Path.Combine(_engine.Snapshots.SnapshotDirectory, tweakId + ".snap"));

            try
            {
                entries = _engine.Snapshots.Load(tweakId);
            }
            catch (Exception)
            {
                continue;
            }

            var row = new ListViewItem(tweak?.Title ?? "(已移除的调整项)")
            {
                SubItems =
                {
                    tweak is null ? "—" : CatalogRegistry.DisplayName(tweak.Category),
                    written.ToString("yyyy-MM-dd HH:mm"),
                    entries.Count.ToString(),
                    tweakId,
                },
                Tag = tweakId,
            };
            _snapshotList.Items.Add(row);
        }

        _snapshotList.EndUpdate();

        if (_snapshotList.Items.Count == 0)
        {
            SetStatus("尚无快照。执行任意写调整后，这里会出现对应条目。", success: true);
        }
    }

    private void OnRestoreSelectedSnapshot(object? sender, EventArgs e)
    {
        if (_snapshotList?.FocusedItem?.Tag is not string tweakId)
        {
            SetStatus("请先在列表中选中一个快照条目。", success: false);
            return;
        }

        string title = CatalogRegistry.All.FirstOrDefault(item => item.Id == tweakId)?.Title ?? tweakId;
        int count = _engine.Snapshots.Load(tweakId).Count;

        var choice = MessageBox.Show(
            this,
            $"「{title}」共 {count} 个注册表值将被恢复为写入前的原值。\n" +
            "原值本就不存在的项会被删除。是否继续？",
            "还原确认",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button2);

        if (choice != DialogResult.Yes)
        {
            SetStatus("已取消还原。", success: true);
            return;
        }

        RestoreResult result = _engine.RestoreSnapshot(tweakId);
        SetStatus($"还原 {title} → {result.Message}", result.Success);
    }

    private void OnViewSnapshotContent(object? sender, EventArgs e)
    {
        if (_snapshotList?.FocusedItem?.Tag is not string tweakId)
        {
            SetStatus("请先在列表中选中一个快照条目。", success: false);
            return;
        }

        try
        {
            string title = CatalogRegistry.All.FirstOrDefault(item => item.Id == tweakId)?.Title ?? tweakId;
            ShowInfoDialog($"快照内容 · {title}", _engine.Snapshots.ReadRaw(tweakId));
        }
        catch (Exception ex)
        {
            SetStatus("读取快照失败：" + ex.Message, success: false);
        }
    }

    private async Task RefreshCardAsync(TweakCard card)
    {
        TweakState state = await _engine.ReadAsync(card.Tweak).ConfigureAwait(true);
        card.ShowState(state);
    }

    private async void OnCardValueChanged(object? sender, TweakValue value)
    {
        if (sender is not TweakCard card)
        {
            return;
        }

        if (card.Tweak.Risk == RiskLevel.High && !ConfirmHighRisk(card.Tweak))
        {
            await RefreshCardAsync(card);
            SetStatus($"已取消：{card.Tweak.Title}", success: true);
            return;
        }

        card.SetBusy(true);

        try
        {
            ApplyResult result = await _engine.ApplyAsync(card.Tweak, value).ConfigureAwait(true);
            SetStatus($"{card.Tweak.Title} → {result.Message}", result.Success);

            // 信息类只读项不写任何状态，采集结果只显示在状态栏会看不到细节，这里用弹窗完整呈现。
            if (card.Tweak is InfoTweak && result.Success)
            {
                ShowInfoDialog(card.Tweak.Title, result.Message);
            }
        }
        finally
        {
            card.SetBusy(false);
        }

        await RefreshCardAsync(card);
    }

    /// <summary>
    /// 只读信息展示窗：等宽字体 + 只读文本框 + 可复制，避免 MessageBox 不支持选中复制的问题。
    /// </summary>
    private void ShowInfoDialog(string title, string content)
    {
        using var dialog = new Form
        {
            Text = title,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.Sizable,
            MinimumSize = new Size(460, 320),
            Size = new Size(620, 460),
            ShowInTaskbar = false,
            MinimizeBox = false,
            Font = new Font("Microsoft YaHei UI", 9F),
        };

        var body = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            WordWrap = true,
            ScrollBars = ScrollBars.Vertical,
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            Font = new Font("Consolas", 9.5F),
            Text = content,
        };

        var buttons = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 48,
            Padding = new Padding(0, 8, 0, 8),
        };

        var copy = new Button
        {
            Text = "复制",
            Width = 88,
            Height = 28,
            FlatStyle = FlatStyle.System,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };

        copy.Click += (_, _) =>
        {
            if (content.Length > 0)
            {
                Clipboard.SetText(content);
            }
        };

        var close = new Button
        {
            Text = "关闭",
            Width = 88,
            Height = 28,
            FlatStyle = FlatStyle.System,
            DialogResult = DialogResult.OK,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
        };

        buttons.Controls.Add(copy);
        buttons.Controls.Add(close);
        buttons.Resize += (_, _) =>
        {
            close.Location = new Point(buttons.Width - close.Width, 8);
            copy.Location = new Point(close.Left - copy.Width - 8, 8);
        };

        dialog.Controls.Add(body);
        dialog.Controls.Add(buttons);
        dialog.AcceptButton = close;
        dialog.CancelButton = close;
        dialog.ShowDialog(this);
    }

    private bool ConfirmHighRisk(ITweak tweak)
    {
        string text =
            $"「{tweak.Title}」属于高风险调整。\n\n{tweak.Description}\n\n" +
            "错误写入可能导致系统组件失效、需要手动修复。是否继续？";

        return MessageBox.Show(
            this,
            text,
            "风险确认",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    private void SetStatus(string message, bool success)
    {
        _statusBar.Text = message;
        _statusBar.ForeColor = success ? Color.FromArgb(90, 90, 90) : Color.FromArgb(196, 43, 28);
    }

    private static string HintFor(TweakCategory category) => category switch
    {
        TweakCategory.System => "任务栏与开始菜单外观。多数即时生效，少数需重启资源管理器（本页末尾提供该动作）。",
        TweakCategory.Explorer => "文件资源管理器行为。写注册表后需重启资源管理器或重新打开窗口才生效。",
        TweakCategory.Privacy => "控制数据外发与搜索联网。标记为谨慎的项若被组策略覆盖，回读会提示不一致。",
        TweakCategory.Performance => "内核与内存相关设置。涉及重启的项会明确标注。",
        TweakCategory.Security => "安全组件开关。关闭后会降低防护能力，均需二次确认。",
        TweakCategory.Apps => "内置应用与商店应用管理。卸载通过 winget 或 Appx 接口执行。",
        TweakCategory.Tools => "一次性维护动作。执行结果通过退出码与输出回显。",
        _ => "系统与硬件信息，只读。",
    };

    private sealed record NavItem(TweakCategory? Category, string Label)
    {
        public override string ToString() => Label;
    }
}
