using Microsoft.Win32;
using Win11EasyConfig.Core.Models;

namespace Win11EasyConfig.Core.Abstractions;

/// <summary>注册表读写的最小契约。实现必须是幂等、无副作用的读，写入后由调用方回读校验。</summary>
public interface IRegistryService
{
    string? ReadString(RegScope scope, string keyPath, string valueName);

    int? ReadInt(RegScope scope, string keyPath, string valueName);

    /// <summary>读取值的注册表类型。键或值不存在时返回 <see cref="RegistryValueKind.Unknown"/>。</summary>
    RegistryValueKind ReadValueKind(RegScope scope, string keyPath, string valueName);

    bool KeyExists(RegScope scope, string keyPath);

    bool ValueExists(RegScope scope, string keyPath, string valueName);

    void WriteInt(RegScope scope, string keyPath, string valueName, int value);

    void WriteString(RegScope scope, string keyPath, string valueName, string value);

    void DeleteValue(RegScope scope, string keyPath, string valueName);
}

/// <summary>外部命令执行契约。统一超时、UTF-8 输出与退出码。</summary>
public interface IProcessRunner
{
    Task<(int ExitCode, string Output)> RunAsync(
        string fileName,
        string arguments,
        TimeSpan? timeout = null,
        CancellationToken cancellationToken = default);
}

/// <summary>服务启动方式。刻意不引用 System.ServiceProcess，降低裁剪与 AOT 风险。</summary>
public enum ServiceStartup
{
    Boot,
    System,
    Automatic,
    Manual,
    Disabled,
}

/// <summary>服务状态查询与启停契约。</summary>
public interface IServiceManager
{
    bool Exists(string serviceName);

    string QueryState(string serviceName);

    void SetStartup(string serviceName, ServiceStartup startup);

    void Start(string serviceName);

    void Stop(string serviceName);
}

/// <summary>调整项执行所需的全部依赖，避免调整项直接 new 具体实现。</summary>
public sealed record TweakContext(
    IRegistryService Registry,
    IProcessRunner Runner,
    IServiceManager Services);
