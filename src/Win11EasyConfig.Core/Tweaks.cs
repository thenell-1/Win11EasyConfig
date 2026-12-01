using System.Globalization;
using Win11EasyConfig.Core.Abstractions;
using Win11EasyConfig.Core.Models;

namespace Win11EasyConfig.Core.Tweaks;

/// <summary>一个可读写、可应用的调整项。所有实现必须无 UI 依赖。</summary>
public interface ITweak
{
    string Id { get; }

    string Title { get; }

    string Description { get; }

    TweakCategory Category { get; }

    TweakKind Kind { get; }

    RiskLevel Risk { get; }

    /// <summary>Choice 项的候选项，其余为空。</summary>
    IReadOnlyList<TweakOption> Options { get; }

    /// <summary>写入前需要留存原值的注册表目标。</summary>
    IReadOnlyList<RegistryTarget> Targets { get; }

    ValueTask<TweakState> ReadAsync(TweakContext context, CancellationToken cancellationToken = default);

    ValueTask<ApplyResult> ApplyAsync(TweakValue value, TweakContext context, CancellationToken cancellationToken = default);
}

public abstract class TweakBase : ITweak
{
    protected TweakBase(
        string id,
        TweakCategory category,
        string title,
        string description,
        TweakKind kind,
        RiskLevel risk)
    {
        Id = id;
        Category = category;
        Title = title;
        Description = description;
        Kind = kind;
        Risk = risk;
    }

    public string Id { get; }

    public string Title { get; }

    public string Description { get; }

    public TweakCategory Category { get; }

    public TweakKind Kind { get; }

    public RiskLevel Risk { get; }

    public virtual IReadOnlyList<TweakOption> Options => Array.Empty<TweakOption>();

    public virtual IReadOnlyList<RegistryTarget> Targets => Array.Empty<RegistryTarget>();

    public abstract ValueTask<TweakState> ReadAsync(TweakContext context, CancellationToken cancellationToken = default);

    public abstract ValueTask<ApplyResult> ApplyAsync(TweakValue value, TweakContext context, CancellationToken cancellationToken = default);
}

/// <summary>注册表开关。值为 DWord 时按整数比较，为字符串时按序数比较；两者都允许"值不存在"表示系统默认。</summary>
public sealed class RegistryTweak : TweakBase
{
    private readonly RegScope _scope;
    private readonly string _keyPath;
    private readonly string _valueName;
    private readonly string _onValue;
    private readonly string _offValue;
    private readonly bool _stringMode;

    public RegistryTweak(
        string id,
        TweakCategory category,
        string title,
        string description,
        RiskLevel risk,
        RegScope scope,
        string keyPath,
        string valueName,
        string onValue,
        string offValue,
        bool stringMode = false)
        : base(id, category, title, description, TweakKind.Toggle, risk)
    {
        _scope = scope;
        _keyPath = keyPath;
        _valueName = valueName;
        _onValue = onValue;
        _offValue = offValue;
        _stringMode = stringMode;
    }

    public override IReadOnlyList<RegistryTarget> Targets => new[] { new RegistryTarget(_scope, _keyPath, _valueName) };

    public override ValueTask<TweakState> ReadAsync(TweakContext context, CancellationToken cancellationToken = default)
    {
        string? raw = _stringMode
            ? context.Registry.ReadString(_scope, _keyPath, _valueName)
            : context.Registry.ReadInt(_scope, _keyPath, _valueName)?.ToString(CultureInfo.InvariantCulture);

        if (raw is null)
        {
            return new ValueTask<TweakState>(TweakState.Unknown("该项未写入，当前为系统默认"));
        }

        bool on = string.Equals(raw, _onValue, StringComparison.Ordinal);
        return new ValueTask<TweakState>(on ? TweakState.On() : TweakState.Off());
    }

    public override ValueTask<ApplyResult> ApplyAsync(TweakValue value, TweakContext context, CancellationToken cancellationToken = default)
    {
        if (!value.Flag.HasValue)
        {
            return new ValueTask<ApplyResult>(ApplyResult.Fail("该调整项需要开/关取值"));
        }

        string raw = value.Flag.Value ? _onValue : _offValue;

        if (_stringMode)
        {
            context.Registry.WriteString(_scope, _keyPath, _valueName, raw);
        }
        else
        {
            if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
            {
                return new ValueTask<ApplyResult>(ApplyResult.Fail($"配置错误：{raw} 不是合法整数"));
            }

            context.Registry.WriteInt(_scope, _keyPath, _valueName, number);
        }

        return new ValueTask<ApplyResult>(ApplyResult.Ok("已写入"));
    }
}

/// <summary>注册表多选项，每个选项对应一个写入值。</summary>
public sealed class ChoiceTweak : TweakBase
{
    private readonly RegScope _scope;
    private readonly string _keyPath;
    private readonly string _valueName;
    private readonly TweakOption[] _options;

    private bool _dwordMode;

    public ChoiceTweak(
        string id,
        TweakCategory category,
        string title,
        string description,
        RiskLevel risk,
        RegScope scope,
        string keyPath,
        string valueName,
        params TweakOption[] options)
        : base(id, category, title, description, TweakKind.Choice, risk)
    {
        _scope = scope;
        _keyPath = keyPath;
        _valueName = valueName;
        _options = options;
    }

    /// <summary>
    /// 声明该项按 REG_DWORD 读写（系统策略类键多为 DWORD），默认按 REG_SZ 读写。
    /// 之所以做成链式方法而不是构造参数：构造参数一旦插在 <c>params TweakOption[]</c> 之前，
    /// 所有只传选项列表的调用点都会把首个 TweakOption 误解为 bool 而编译失败。
    /// <para>
    /// 注册表值类型由系统消费者决定，选错类型会出现"写入成功但系统不认"的假生效，
    /// 因此每个 Choice 项都必须先确认目标键的真实类型再决定是否调用本方法。
    /// </para>
    /// </summary>
    public ChoiceTweak AsDword()
    {
        _dwordMode = true;
        return this;
    }

    public override IReadOnlyList<TweakOption> Options => _options;

    public override IReadOnlyList<RegistryTarget> Targets => new[] { new RegistryTarget(_scope, _keyPath, _valueName) };

    public override ValueTask<TweakState> ReadAsync(TweakContext context, CancellationToken cancellationToken = default)
    {
        string? raw = _dwordMode
            ? context.Registry.ReadInt(_scope, _keyPath, _valueName)?.ToString(CultureInfo.InvariantCulture)
            : context.Registry.ReadString(_scope, _keyPath, _valueName);

        if (raw is null)
        {
            return new ValueTask<TweakState>(TweakState.Unknown(null, "未写入（跟随系统默认）"));
        }

        TweakOption? match = _options.FirstOrDefault(o => string.Equals(o.Value, raw, StringComparison.Ordinal));
        return new ValueTask<TweakState>(match is null
            ? TweakState.Unknown(null, $"未识别：{raw}")
            : new TweakState(null, match.Label));
    }

    public override ValueTask<ApplyResult> ApplyAsync(TweakValue value, TweakContext context, CancellationToken cancellationToken = default)
    {
        TweakOption? option = _options.FirstOrDefault(o => string.Equals(o.Value, value.Text, StringComparison.Ordinal));
        if (option is null)
        {
            return new ValueTask<ApplyResult>(ApplyResult.Fail("未匹配到候选值"));
        }

        if (!_dwordMode)
        {
            context.Registry.WriteString(_scope, _keyPath, _valueName, option.Value);
            return new ValueTask<ApplyResult>(ApplyResult.Ok("已写入"));
        }

        if (!int.TryParse(option.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
        {
            return new ValueTask<ApplyResult>(ApplyResult.Fail($"配置错误：{option.Value} 不是合法整数"));
        }

        context.Registry.WriteInt(_scope, _keyPath, _valueName, number);
        return new ValueTask<ApplyResult>(ApplyResult.Ok("已写入"));
    }
}

/// <summary>一次性动作项。点击后执行命令并回显退出码，不保存状态。</summary>
public sealed class CommandTweak : TweakBase
{
    private readonly string _fileName;
    private readonly string _arguments;
    private readonly string _successMessage;

    public CommandTweak(
        string id,
        TweakCategory category,
        string title,
        string description,
        RiskLevel risk,
        string fileName,
        string arguments,
        string successMessage = "执行完成")
        : base(id, category, title, description, TweakKind.Action, risk)
    {
        _fileName = fileName;
        _arguments = arguments;
        _successMessage = successMessage;
    }

    public override ValueTask<TweakState> ReadAsync(TweakContext context, CancellationToken cancellationToken = default)
        => new(TweakState.Unknown("动作项无持久状态", "按需执行"));

    public override async ValueTask<ApplyResult> ApplyAsync(TweakValue value, TweakContext context, CancellationToken cancellationToken = default)
    {
        (int exitCode, string output) = await context.Runner
            .RunAsync(_fileName, _arguments, TimeSpan.FromSeconds(90), cancellationToken)
            .ConfigureAwait(false);

        return exitCode == 0
            ? ApplyResult.Ok(_successMessage)
            : ApplyResult.Fail($"命令返回 {exitCode}：{Trim(output)}");
    }

    private static string Trim(string text)
        => text.Length <= 300 ? text : text[..300] + "…";
}

/// <summary>组合项：一次切换联动多个子项（例如写值 + 重启资源管理器）。</summary>
public sealed class CompositeTweak : TweakBase
{
    private readonly ITweak[] _children;

    public CompositeTweak(
        string id,
        TweakCategory category,
        string title,
        string description,
        RiskLevel risk,
        params ITweak[] children)
        : base(id, category, title, description, TweakKind.Toggle, risk)
    {
        _children = children;
    }

    public override IReadOnlyList<RegistryTarget> Targets
        => _children.SelectMany(c => c.Targets).ToArray();

    public override ValueTask<TweakState> ReadAsync(TweakContext context, CancellationToken cancellationToken = default)
        => _children.Length == 0
            ? new ValueTask<TweakState>(TweakState.Unknown(null, "无子项"))
            : _children[0].ReadAsync(context, cancellationToken);

    public override async ValueTask<ApplyResult> ApplyAsync(TweakValue value, TweakContext context, CancellationToken cancellationToken = default)
    {
        foreach (ITweak child in _children)
        {
            ApplyResult result = await child.ApplyAsync(value, context, cancellationToken).ConfigureAwait(false);
            if (!result.Success)
            {
                return ApplyResult.Fail($"{child.Title} 失败：{result.Message}");
            }
        }

        return ApplyResult.Ok("已应用全部子项");
    }
}

/// <summary>
/// 注册表数值项。写入 REG_DWORD，并在应用前做范围校验。
/// 范围校验的意义：像 MenuShowDelay 这类键只接受 0~4000，超出范围系统静默忽略，
/// 表现为"写入成功但界面没变化"，属于最难排查的一类假生效。
/// </summary>
public sealed class NumberTweak : TweakBase
{
    private readonly RegScope _scope;
    private readonly string _keyPath;
    private readonly string _valueName;
    private readonly int _min;
    private readonly int _max;
    private readonly int? _defaultValue;

    public NumberTweak(
        string id,
        TweakCategory category,
        string title,
        string description,
        RiskLevel risk,
        RegScope scope,
        string keyPath,
        string valueName,
        int min,
        int max,
        int? defaultValue = null)
        : base(id, category, title, description, TweakKind.Number, risk)
    {
        _scope = scope;
        _keyPath = keyPath;
        _valueName = valueName;
        _min = min;
        _max = max;
        _defaultValue = defaultValue;
    }

    public int Min => _min;

    public int Max => _max;

    public int DefaultValue => _defaultValue ?? _min;

    public override IReadOnlyList<RegistryTarget> Targets => new[] { new RegistryTarget(_scope, _keyPath, _valueName) };

    public override ValueTask<TweakState> ReadAsync(TweakContext context, CancellationToken cancellationToken = default)
    {
        int? raw = context.Registry.ReadInt(_scope, _keyPath, _valueName);
        return raw is null
            ? new ValueTask<TweakState>(TweakState.Unknown(null, "未写入（系统默认）"))
            : new ValueTask<TweakState>(new TweakState(null, raw.Value.ToString(CultureInfo.InvariantCulture)));
    }

    public override ValueTask<ApplyResult> ApplyAsync(TweakValue value, TweakContext context, CancellationToken cancellationToken = default)
    {
        if (!int.TryParse(value.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
        {
            return new ValueTask<ApplyResult>(ApplyResult.Fail("该调整项需要整数值"));
        }

        if (number < _min || number > _max)
        {
            return new ValueTask<ApplyResult>(ApplyResult.Fail($"取值必须在 {_min}~{_max} 之间"));
        }

        context.Registry.WriteInt(_scope, _keyPath, _valueName, number);
        return new ValueTask<ApplyResult>(ApplyResult.Ok("已写入"));
    }
}

/// <summary>
/// 只读信息项：无持久状态，点击后由收集器拼装文本并回显。
/// 收集器抛出的异常由引擎统一捕获，最终显示为失败原因。
/// </summary>
public sealed class InfoTweak : TweakBase
{
    private readonly Func<TweakContext, CancellationToken, Task<string>> _collector;

    public InfoTweak(
        string id,
        TweakCategory category,
        string title,
        string description,
        Func<TweakContext, CancellationToken, Task<string>> collector)
        : base(id, category, title, description, TweakKind.Action, RiskLevel.Low)
    {
        _collector = collector;
    }

    public override ValueTask<TweakState> ReadAsync(TweakContext context, CancellationToken cancellationToken = default)
        => new(TweakState.Unknown(null, "只读信息，点击查看"));

    public override async ValueTask<ApplyResult> ApplyAsync(TweakValue value, TweakContext context, CancellationToken cancellationToken = default)
    {
        string text = await _collector(context, cancellationToken).ConfigureAwait(false);
        return ApplyResult.Ok(text);
    }
}
