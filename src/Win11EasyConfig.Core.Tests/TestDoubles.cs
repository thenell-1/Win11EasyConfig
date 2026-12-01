using Microsoft.Win32;
using Win11EasyConfig.Core.Abstractions;
using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Services;

namespace Win11EasyConfig.Core.Tests;

/// <summary>
/// 内存注册表假实现。语义对齐 Win32RegistryService：
/// 同一键名下 DWORD 与字符串互斥（后写覆盖），读操作静默返回 null。
/// 另提供两类故障注入：静默忽略写入（模拟回读不一致）与抛出安全异常。
/// </summary>
public sealed class FakeRegistry : IRegistryService
{
    private readonly Dictionary<string, int> _ints = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _strings = new(StringComparer.Ordinal);

    /// <summary>写入这些键路径时静默丢弃（写入返回成功但系统不认 → 回读不一致）。</summary>
    public HashSet<string> SilentIgnoreKeys { get; } = new(StringComparer.Ordinal);

    /// <summary>写入这些键路径时抛出 SecurityException（模拟安全策略拒绝）。</summary>
    public HashSet<string> ThrowingKeys { get; } = new(StringComparer.Ordinal);

    private static string Key(RegScope scope, string keyPath, string valueName)
        => $"{scope}|{keyPath}|{valueName}";

    public string? ReadString(RegScope scope, string keyPath, string valueName)
    {
        string k = Key(scope, keyPath, valueName);
        if (_ints.TryGetValue(k, out int number))
        {
            return number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        return _strings.TryGetValue(k, out string? text) ? text : null;
    }

    public int? ReadInt(RegScope scope, string keyPath, string valueName)
    {
        string? raw = ReadString(scope, keyPath, valueName);
        return int.TryParse(raw, out int number) ? number : null;
    }

    public RegistryValueKind ReadValueKind(RegScope scope, string keyPath, string valueName)
    {
        string k = Key(scope, keyPath, valueName);
        if (_ints.ContainsKey(k))
        {
            return RegistryValueKind.DWord;
        }

        return _strings.ContainsKey(k) ? RegistryValueKind.String : RegistryValueKind.Unknown;
    }

    public bool KeyExists(RegScope scope, string keyPath)
        => _ints.Keys.Any(k => k.StartsWith($"{scope}|{keyPath}|", StringComparison.Ordinal))
        || _strings.Keys.Any(k => k.StartsWith($"{scope}|{keyPath}|", StringComparison.Ordinal));

    public bool ValueExists(RegScope scope, string keyPath, string valueName)
        => _ints.ContainsKey(Key(scope, keyPath, valueName))
        || _strings.ContainsKey(Key(scope, keyPath, valueName));

    public void WriteInt(RegScope scope, string keyPath, string valueName, int value)
    {
        if (!EnsureWritable(keyPath))
        {
            return; // 静默忽略：调用方以为写入成功，但状态未变
        }

        string k = Key(scope, keyPath, valueName);
        _strings.Remove(k);
        _ints[k] = value;
    }

    public void WriteString(RegScope scope, string keyPath, string valueName, string value)
    {
        if (!EnsureWritable(keyPath))
        {
            return;
        }

        string k = Key(scope, keyPath, valueName);
        _ints.Remove(k);
        _strings[k] = value;
    }

    public void DeleteValue(RegScope scope, string keyPath, string valueName)
    {
        string k = Key(scope, keyPath, valueName);
        _ints.Remove(k);
        _strings.Remove(k);
    }

    /// <summary>预置一个 DWORD 值，绕过故障注入（模拟系统里本来就有的键）。</summary>
    public void SeedInt(RegScope scope, string keyPath, string valueName, int value)
    {
        string k = Key(scope, keyPath, valueName);
        _strings.Remove(k);
        _ints[k] = value;
    }

    /// <summary>预置一个 REG_SZ 值，绕过故障注入。</summary>
    public void SeedString(RegScope scope, string keyPath, string valueName, string value)
    {
        string k = Key(scope, keyPath, valueName);
        _ints.Remove(k);
        _strings[k] = value;
    }

    public int? PeekInt(RegScope scope, string keyPath, string valueName)
        => _ints.TryGetValue(Key(scope, keyPath, valueName), out int v) ? v : null;

    public string? PeekString(RegScope scope, string keyPath, string valueName)
        => _strings.TryGetValue(Key(scope, keyPath, valueName), out string? v) ? v : null;

    /// <summary>返回 false 表示该键路径的写入被静默忽略（调用方以为成功但状态未变）。</summary>
    private bool EnsureWritable(string keyPath)
    {
        if (ThrowingKeys.Contains(keyPath))
        {
            throw new System.Security.SecurityException($"模拟拒绝写入 {keyPath}");
        }

        return !SilentIgnoreKeys.Contains(keyPath);
    }
}

/// <summary>进程执行假实现：返回预设退出码与输出，并记录每次调用。</summary>
public sealed class FakeRunner : IProcessRunner
{
    public int ExitCode { get; set; } = 0;

    public string Output { get; set; } = string.Empty;

    public List<(string FileName, string Arguments)> Calls { get; } = new();

    public Task<(int ExitCode, string Output)> RunAsync(
        string fileName,
        string arguments,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        Calls.Add((fileName, arguments));
        return Task.FromResult((ExitCode, Output));
    }
}

/// <summary>服务管理假实现：恒返回存在 / 已停止。</summary>
public sealed class FakeServices : IServiceManager
{
    public bool Exists(string serviceName) => true;

    public string QueryState(string serviceName) => "STOPPED";

    public void SetStartup(string serviceName, ServiceStartup startup)
    {
    }

    public void Start(string serviceName)
    {
    }

    public void Stop(string serviceName)
    {
    }
}
