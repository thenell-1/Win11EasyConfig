using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.Win32;
using Win11EasyConfig.Core.Abstractions;
using Win11EasyConfig.Core.Models;

namespace Win11EasyConfig.Core.Services;

/// <summary>Win32 注册表实现。所有读操作静默返回 null，写操作向上抛，交由引擎统一分类。</summary>
public sealed class Win32RegistryService : IRegistryService
{
    private static RegistryKey BaseKey(RegScope scope)
        => scope == RegScope.LocalMachine ? Registry.LocalMachine : Registry.CurrentUser;

    public string? ReadString(RegScope scope, string keyPath, string valueName)
    {
        using RegistryKey? key = BaseKey(scope).OpenSubKey(keyPath, writable: false);
        object? value = key?.GetValue(valueName);

        return value switch
        {
            null => null,
            int number => number.ToString(CultureInfo.InvariantCulture),
            long number => number.ToString(CultureInfo.InvariantCulture),
            string text => text,
            byte[] bytes => Convert.ToBase64String(bytes),
            string[] array => string.Join(';', array),
            _ => value.ToString(),
        };
    }

    public int? ReadInt(RegScope scope, string keyPath, string valueName)
    {
        string? raw = ReadString(scope, keyPath, valueName);
        return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)
            ? number
            : null;
    }

    public RegistryValueKind ReadValueKind(RegScope scope, string keyPath, string valueName)
    {
        using RegistryKey? key = BaseKey(scope).OpenSubKey(keyPath, writable: false);
        if (key is null || Array.IndexOf(key.GetValueNames(), valueName) < 0)
        {
            return RegistryValueKind.Unknown;
        }

        return key.GetValueKind(valueName);
    }

    public bool KeyExists(RegScope scope, string keyPath)
    {
        using RegistryKey? key = BaseKey(scope).OpenSubKey(keyPath, writable: false);
        return key is not null;
    }

    public bool ValueExists(RegScope scope, string keyPath, string valueName)
    {
        using RegistryKey? key = BaseKey(scope).OpenSubKey(keyPath, writable: false);
        if (key is null)
        {
            return false;
        }

        return Array.IndexOf(key.GetValueNames(), valueName) >= 0;
    }

    public void WriteInt(RegScope scope, string keyPath, string valueName, int value)
    {
        using RegistryKey key = BaseKey(scope).CreateSubKey(keyPath, writable: true);
        key.SetValue(valueName, value, RegistryValueKind.DWord);
    }

    public void WriteString(RegScope scope, string keyPath, string valueName, string value)
    {
        using RegistryKey key = BaseKey(scope).CreateSubKey(keyPath, writable: true);
        key.SetValue(valueName, value, RegistryValueKind.String);
    }

    public void DeleteValue(RegScope scope, string keyPath, string valueName)
    {
        using RegistryKey? key = BaseKey(scope).OpenSubKey(keyPath, writable: true);
        key?.DeleteValue(valueName, throwOnMissingValue: false);
    }
}

/// <summary>子进程执行实现。统一 UTF-8、无窗口、可取消与超时。</summary>
public sealed class ShellProcessRunner : IProcessRunner
{
    public async Task<(int ExitCode, string Output)> RunAsync(
        string fileName,
        string arguments,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default)
    {
        var startInfo = new ProcessStartInfo(fileName, arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        Task<string> stdout = process.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> stderr = process.StandardError.ReadToEndAsync(cancellationToken);

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout ?? TimeSpan.FromSeconds(60));

        try
        {
            await process.WaitForExitAsync(timeoutSource.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch (InvalidOperationException)
            {
                // 进程已退出，忽略。
            }

            return (-1, "命令执行超时或已取消");
        }

        string output = (await stdout.ConfigureAwait(false)) + (await stderr.ConfigureAwait(false));
        return (process.ExitCode, output.Trim());
    }
}

/// <summary>基于 sc.exe 的服务管理实现，避免引入 System.ServiceProcess 带来的裁剪风险。</summary>
public sealed class ScServiceManager : IServiceManager
{
    private readonly IProcessRunner _runner;

    public ScServiceManager(IProcessRunner runner) => _runner = runner;

    public bool Exists(string serviceName)
        => _runner.RunAsync("sc.exe", $"query \"{serviceName}\"").GetAwaiter().GetResult().ExitCode == 0;

    public string QueryState(string serviceName)
    {
        (int exitCode, string output) = _runner
            .RunAsync("sc.exe", $"query \"{serviceName}\"")
            .GetAwaiter()
            .GetResult();

        if (exitCode != 0)
        {
            return "NotFound";
        }

        int index = output.IndexOf("STATE", StringComparison.OrdinalIgnoreCase);
        return index < 0 ? "Unknown" : output[index..].Split('\n')[0].Trim();
    }

    public void SetStartup(string serviceName, ServiceStartup startup)
    {
        string mode = startup switch
        {
            ServiceStartup.Boot => "boot",
            ServiceStartup.System => "system",
            ServiceStartup.Automatic => "auto",
            ServiceStartup.Manual => "demand",
            _ => "disabled",
        };

        // sc.exe 语法要求等号后带空格。
        _runner.RunAsync("sc.exe", $"config \"{serviceName}\" start= {mode}").GetAwaiter().GetResult();
    }

    public void Start(string serviceName)
        => _runner.RunAsync("sc.exe", $"start \"{serviceName}\"").GetAwaiter().GetResult();

    public void Stop(string serviceName)
        => _runner.RunAsync("sc.exe", $"stop \"{serviceName}\"").GetAwaiter().GetResult();
}
