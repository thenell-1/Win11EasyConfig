using System.Globalization;
using System.Text;
using Microsoft.Win32;
using Win11EasyConfig.Core.Abstractions;
using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;

namespace Win11EasyConfig.Core.Engine;

/// <summary>一条快照记录：某个注册表目标写入前的原值。Exists 为 false 表示原值本就不存在。</summary>
public sealed record SnapshotEntry(
    RegScope Scope,
    string KeyPath,
    string ValueName,
    RegistryValueKind Kind,
    bool Exists,
    string? DecodedValue);

/// <summary>写入前的原值快照。同名快照只写一次，保留最初的系统原值。</summary>
public sealed class SnapshotStore
{
    private readonly string _directory;

    public SnapshotStore(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(_directory);
    }

    public string SnapshotDirectory => _directory;

    public void Capture(ITweak tweak, IRegistryService registry)
    {
        if (tweak.Targets.Count == 0)
        {
            return;
        }

        string path = Path.Combine(_directory, tweak.Id + ".snap");
        if (File.Exists(path))
        {
            return;
        }

        var builder = new StringBuilder();
        builder.AppendLine("# " + tweak.Id);
        // v2 格式：scope|key|name|kind|base64(value)。kind 为空表示原值不存在。
        // v1（无 kind 列）的旧快照仍可读取，还原时按字符串写回。
        builder.AppendLine("# scope|key|name|kind|base64(value)");

        foreach (RegistryTarget target in tweak.Targets)
        {
            RegistryValueKind kind = registry.ReadValueKind(target.Scope, target.KeyPath, target.ValueName);
            string? value = registry.ReadString(target.Scope, target.KeyPath, target.ValueName);
            string kindName = kind == RegistryValueKind.Unknown ? string.Empty : kind.ToString();
            string encoded = value is null
                ? string.Empty
                : Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
            builder.AppendLine($"{target.Scope}|{target.KeyPath}|{target.ValueName}|{kindName}|{encoded}");
        }

        File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
    }

    /// <summary>列出所有快照对应的调整项 ID（文件名去扩展名）。</summary>
    public IReadOnlyList<string> ListIds()
        => Directory.GetFiles(_directory, "*.snap")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(id => id is not null)
            .Cast<string>()
            .Order(StringComparer.Ordinal)
            .ToArray();

    /// <summary>读取快照原文（含注释头），供界面查看。</summary>
    public string ReadRaw(string tweakId)
        => File.ReadAllText(Path.Combine(_directory, tweakId + ".snap"), Encoding.UTF8);

    /// <summary>解析快照文件。文件不存在返回空集；兼容 v1（4 列，无 kind）与 v2（5 列）格式。</summary>
    public IReadOnlyList<SnapshotEntry> Load(string tweakId)
    {
        string path = Path.Combine(_directory, tweakId + ".snap");
        if (!File.Exists(path))
        {
            return Array.Empty<SnapshotEntry>();
        }

        var entries = new List<SnapshotEntry>();

        foreach (string line in File.ReadLines(path))
        {
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            string[] parts = line.Split('|');
            if (parts.Length is not (4 or 5))
            {
                continue;
            }

            if (!Enum.TryParse(parts[0], out RegScope scope))
            {
                continue;
            }

            string kindName = parts.Length == 5 ? parts[3] : string.Empty;
            string encoded = parts[^1];
            bool exists = kindName.Length > 0 || encoded.Length > 0;
            string? decoded = encoded.Length > 0
                ? Encoding.UTF8.GetString(Convert.FromBase64String(encoded))
                : null;

            entries.Add(new SnapshotEntry(
                scope,
                parts[1],
                parts[2],
                Enum.TryParse<RegistryValueKind>(kindName, out RegistryValueKind kind) ? kind : RegistryValueKind.Unknown,
                exists,
                decoded));
        }

        return entries;
    }
}

/// <summary>一次快照还原的结果。</summary>
public sealed record RestoreResult(bool Success, int RestoredCount, string Message)
{
    public static RestoreResult Ok(int count, string message) => new(true, count, message);

    public static RestoreResult Fail(string message) => new(false, 0, message);
}

/// <summary>调整项执行入口：读 -> 快照 -> 写 -> 回读校验。</summary>
public sealed class TweakEngine
{
    private readonly TweakContext _context;
    private readonly SnapshotStore _snapshots;

    public TweakEngine(TweakContext context, SnapshotStore snapshots)
    {
        _context = context;
        _snapshots = snapshots;
    }

    public TweakContext Context => _context;

    /// <summary>快照存储，供界面层查看与还原。</summary>
    public SnapshotStore Snapshots => _snapshots;

    /// <summary>
    /// 把某个调整项的全部快照目标恢复为写入前的原值：
    /// 原值不存在的删除该注册表值；DWORD 按整数写回；其余按字符串写回。
    /// 快照文件不随还原删除，可反复还原。
    /// </summary>
    public RestoreResult RestoreSnapshot(string tweakId)
    {
        try
        {
            IReadOnlyList<SnapshotEntry> entries = _snapshots.Load(tweakId);
            if (entries.Count == 0)
            {
                return RestoreResult.Fail("快照不存在或内容为空。");
            }

            int restored = 0;
            var errors = new List<string>();

            foreach (SnapshotEntry entry in entries)
            {
                try
                {
                    if (!entry.Exists)
                    {
                        // 原值本就不存在：删除即还原。
                        _context.Registry.DeleteValue(entry.Scope, entry.KeyPath, entry.ValueName);
                    }
                    else if (entry.Kind == RegistryValueKind.DWord
                        && int.TryParse(entry.DecodedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                    {
                        _context.Registry.WriteInt(entry.Scope, entry.KeyPath, entry.ValueName, number);
                    }
                    else if (entry.DecodedValue is not null)
                    {
                        // 旧格式快照（无 kind）或非 DWORD 类型，按字符串写回。
                        _context.Registry.WriteString(entry.Scope, entry.KeyPath, entry.ValueName, entry.DecodedValue);
                    }

                    restored++;
                }
                catch (Exception ex)
                {
                    errors.Add($"{entry.KeyPath}\\{entry.ValueName}：{ex.Message}");
                }
            }

            if (errors.Count > 0)
            {
                return RestoreResult.Ok(restored,
                    $"已还原 {restored}/{entries.Count} 项，失败：{string.Join("；", errors)}");
            }

            return RestoreResult.Ok(entries.Count, $"已还原 {entries.Count} 个注册表值。");
        }
        catch (UnauthorizedAccessException ex)
        {
            return RestoreResult.Fail("权限不足，请以管理员身份运行。详情：" + ex.Message);
        }
        catch (System.Security.SecurityException ex)
        {
            return RestoreResult.Fail("被安全策略拒绝：" + ex.Message);
        }
        catch (Exception ex)
        {
            return RestoreResult.Fail(ex.GetType().Name + "：" + ex.Message);
        }
    }

    public ValueTask<TweakState> ReadAsync(ITweak tweak, CancellationToken cancellationToken = default)
    {
        try
        {
            return tweak.ReadAsync(_context, cancellationToken);
        }
        catch (Exception ex)
        {
            return new ValueTask<TweakState>(TweakState.Unknown(ex.Message));
        }
    }

    public async Task<ApplyResult> ApplyAsync(ITweak tweak, TweakValue value, CancellationToken cancellationToken = default)
    {
        try
        {
            _snapshots.Capture(tweak, _context.Registry);

            ApplyResult result = await tweak.ApplyAsync(value, _context, cancellationToken).ConfigureAwait(false);
            if (!result.Success)
            {
                return result;
            }

            // 动作项没有持久状态，不回读。
            if (tweak.Kind == TweakKind.Action)
            {
                return result;
            }

            TweakState after = await tweak.ReadAsync(_context, cancellationToken).ConfigureAwait(false);

            if (tweak.Kind == TweakKind.Toggle && value.Flag.HasValue)
            {
                if (after.IsOn == value.Flag.Value)
                {
                    return new ApplyResult(true, "已生效（回读一致）", true);
                }

                return ApplyResult.Fail(
                    $"写入成功但回读不一致（当前：{after.Display}）。可能被组策略、UCPD 或安全软件拦截。");
            }

            return result;
        }
        catch (UnauthorizedAccessException ex)
        {
            return ApplyResult.Fail("权限不足，请以管理员身份运行。详情：" + ex.Message);
        }
        catch (System.Security.SecurityException ex)
        {
            return ApplyResult.Fail("被安全策略拒绝：" + ex.Message);
        }
        catch (IOException ex)
        {
            return ApplyResult.Fail("写入失败：" + ex.Message);
        }
        catch (Exception ex)
        {
            return ApplyResult.Fail(ex.GetType().Name + "：" + ex.Message);
        }
    }
}
