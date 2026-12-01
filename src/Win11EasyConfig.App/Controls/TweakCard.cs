using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.App.Controls;

/// <summary>单个调整项卡片：标题 + 说明 + 状态 + 操作控件。所有写操作通过 <see cref="ValueChanged"/> 上交。</summary>
public sealed class TweakCard : Panel
{
    private const int PadX = 18;
    private const int CardHeight = 108;

    private readonly ITweak _tweak;
    private readonly Label _title;
    private readonly Label _description;
    private readonly Label _state;
    private readonly ToggleSwitch? _toggle;
    private readonly ComboBox? _combo;
    private readonly NumericUpDown? _number;
    private readonly Button? _actionButton;
    private bool _suppress;

    public TweakCard(ITweak tweak)
    {
        _tweak = tweak;

        Height = CardHeight;
        BackColor = Color.White;
        Margin = new Padding(0);
        SetStyle(
            ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint,
            true);

        _title = new Label
        {
            Text = tweak.Title,
            Font = new Font("Microsoft YaHei UI", 10.5F, FontStyle.Bold),
            AutoSize = false,
            Height = 24,
            ForeColor = Color.FromArgb(32, 32, 32),
            UseMnemonic = false,
        };

        _description = new Label
        {
            Text = tweak.Description,
            Font = new Font("Microsoft YaHei UI", 9F),
            AutoSize = false,
            Height = 38,
            ForeColor = Color.FromArgb(112, 112, 112),
            UseMnemonic = false,
        };

        _state = new Label
        {
            Text = "读取中…",
            Font = new Font("Microsoft YaHei UI", 8.5F),
            AutoSize = true,
            ForeColor = Color.FromArgb(150, 150, 150),
            UseMnemonic = false,
        };

        if (tweak.Risk == RiskLevel.High)
        {
            _title.Text = tweak.Title + "   [高风险]";
            _title.ForeColor = Color.FromArgb(196, 43, 28);
        }
        else if (tweak.Risk == RiskLevel.Medium)
        {
            _title.Text = tweak.Title + "   [谨慎]";
            _title.ForeColor = Color.FromArgb(157, 93, 0);
        }

        Controls.Add(_title);
        Controls.Add(_description);
        Controls.Add(_state);

        switch (tweak.Kind)
        {
            case TweakKind.Toggle:
                _toggle = new ToggleSwitch { Size = new Size(52, 28) };
                _toggle.CheckedChanged += OnToggleChanged;
                Controls.Add(_toggle);
                break;

            case TweakKind.Choice:
                _combo = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Width = 180,
                    Font = new Font("Microsoft YaHei UI", 9F),
                };

                foreach (TweakOption option in tweak.Options)
                {
                    _combo.Items.Add(option.Label);
                }

                _combo.SelectedIndexChanged += OnChoiceChanged;
                Controls.Add(_combo);
                break;

            case TweakKind.Number:
                var numberTweak = tweak as NumberTweak;
                int min = numberTweak?.Min ?? 0;
                int max = numberTweak?.Max ?? 10000;

                _number = new NumericUpDown
                {
                    Width = 96,
                    Minimum = min,
                    Maximum = max,
                    Font = new Font("Microsoft YaHei UI", 9F),
                    TextAlign = HorizontalAlignment.Right,
                };

                // NumericUpDown 的 Value 必须在 Minimum/Maximum 设定之后才能赋值，
                // 否则会抛 ArgumentOutOfRangeException。
                _number.Value = Math.Clamp(numberTweak?.DefaultValue ?? min, min, max);
                _number.ValueChanged += OnNumberChanged;
                Controls.Add(_number);
                break;

            default:
                _actionButton = new Button
                {
                    Text = tweak is InfoTweak ? "查看" : "执行",
                    Width = 88,
                    Height = 30,
                    FlatStyle = FlatStyle.System,
                };

                _actionButton.Click += OnActionClick;
                Controls.Add(_actionButton);
                break;
        }

        LayoutContent();
    }

    public event EventHandler<TweakValue>? ValueChanged;

    public ITweak Tweak => _tweak;

    public void SetBusy(bool busy)
    {
        if (_toggle is not null)
        {
            _toggle.Enabled = !busy;
        }

        if (_combo is not null)
        {
            _combo.Enabled = !busy;
        }

        if (_actionButton is not null)
        {
            _actionButton.Enabled = !busy;
        }
    }

    /// <summary>回显状态。必须由调用方在读取完成后调用，避免 UI 与注册表实际值脱节。</summary>
    public void ShowState(TweakState state)
    {
        _suppress = true;

        try
        {
            if (state.Error is not null)
            {
                _state.Text = state.Error;
                _state.ForeColor = Color.FromArgb(196, 43, 28);
            }
            else
            {
                _state.Text = state.Display;
                _state.ForeColor = Color.FromArgb(150, 150, 150);
            }

            if (_toggle is not null)
            {
                _toggle.Checked = state.IsOn ?? false;
            }

            if (_combo is not null)
            {
                int index = -1;
                for (int i = 0; i < _combo.Items.Count; i++)
                {
                    if (string.Equals(_combo.Items[i] as string, state.Display, StringComparison.Ordinal))
                    {
                        index = i;
                        break;
                    }
                }

                _combo.SelectedIndex = index;
            }

            if (_number is not null && int.TryParse(state.Display, out int current))
            {
                _number.Value = Math.Clamp(current, (int)_number.Minimum, (int)_number.Maximum);
            }
        }
        finally
        {
            _suppress = false;
        }

        LayoutContent();
    }

    protected override void OnResize(EventArgs eventargs)
    {
        base.OnResize(eventargs);
        LayoutContent();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        using var border = new Pen(Color.FromArgb(233, 233, 233));
        e.Graphics.DrawRectangle(border, 0, 0, Width - 1, Height - 1);
    }

    private void LayoutContent()
    {
        int rightEdge = Width - PadX;
        int controlWidth = _combo is not null ? 180
            : _number is not null ? 96
            : _actionButton is not null ? 88
            : 52;
        int textWidth = Math.Max(160, rightEdge - controlWidth - PadX - 24);

        _title.SetBounds(PadX, 16, textWidth, 24);
        _description.SetBounds(PadX, 42, textWidth, 38);
        _state.Location = new Point(PadX, 82);

        if (_toggle is not null)
        {
            _toggle.Location = new Point(rightEdge - _toggle.Width, 40);
        }
        else if (_combo is not null)
        {
            _combo.Location = new Point(rightEdge - _combo.Width, 38);
        }
        else if (_number is not null)
        {
            _number.Location = new Point(rightEdge - _number.Width, 40);
        }
        else if (_actionButton is not null)
        {
            _actionButton.Location = new Point(rightEdge - _actionButton.Width, 36);
        }
    }

    private void OnToggleChanged(object? sender, EventArgs e)
    {
        if (_suppress || _toggle is null)
        {
            return;
        }

        ValueChanged?.Invoke(this, _toggle.Checked ? TweakValue.On : TweakValue.Off);
    }

    private void OnChoiceChanged(object? sender, EventArgs e)
    {
        if (_suppress || _combo is null || _combo.SelectedIndex < 0)
        {
            return;
        }

        IReadOnlyList<TweakOption> options = _tweak.Options;
        if (_combo.SelectedIndex >= options.Count)
        {
            return;
        }

        ValueChanged?.Invoke(this, TweakValue.Of(options[_combo.SelectedIndex].Value));
    }

    private void OnNumberChanged(object? sender, EventArgs e)
    {
        if (_suppress || _number is null)
        {
            return;
        }

        ValueChanged?.Invoke(
            this,
            TweakValue.Of(((int)_number.Value).ToString(CultureInfo.InvariantCulture)));
    }

    private void OnActionClick(object? sender, EventArgs e)
        => ValueChanged?.Invoke(this, TweakValue.None);
}
