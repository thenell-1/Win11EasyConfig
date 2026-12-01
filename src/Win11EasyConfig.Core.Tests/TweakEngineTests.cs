using Microsoft.Win32;
using Win11EasyConfig.Core.Abstractions;
using Win11EasyConfig.Core.Engine;
using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Services;
using Win11EasyConfig.Core.Tweaks;
using Xunit;

namespace Win11EasyConfig.Core.Tests;

/// <summary>TweakEngine 四条主分支：写入生效、回读不一致、动作项不回读、异常分类。</summary>
public sealed class TweakEngineTests
{
    private static (TweakEngine Engine, FakeRegistry Registry, string SnapshotDir) CreateEngine()
    {
        string dir = Path.Combine(Path.GetTempPath(), "wec-tests-" + Guid.NewGuid().ToString("N"));
        var registry = new FakeRegistry();
        var engine = new TweakEngine(
            new TweakContext(registry, new FakeRunner(), new FakeServices()),
            new SnapshotStore(dir));
        return (engine, registry, dir);
    }

    private static RegistryTweak MakeToggle() => new(
        "test.toggle", TweakCategory.System, "测试开关", "用于测试的开关项", RiskLevel.Low,
        RegScope.CurrentUser, @"SOFTWARE\Win11EasyConfigTest", "Enabled", "1", "0");

    [Fact]
    public async Task ApplyAsync_Toggle_MissingDefault_WritesAndVerifies()
    {
        var (engine, registry, dir) = CreateEngine();
        try
        {
            RegistryTweak tweak = MakeToggle();

            // 初始无值：读取应为"无法判定"，Error 提示系统默认
            TweakState before = await engine.ReadAsync(tweak);
            Assert.Null(before.IsOn);
            Assert.Contains("系统默认", before.Error);

            ApplyResult result = await engine.ApplyAsync(tweak, TweakValue.On);

            Assert.True(result.Success);
            Assert.True(result.Verified);
            Assert.Equal(1, registry.PeekInt(RegScope.CurrentUser, @"SOFTWARE\Win11EasyConfigTest", "Enabled"));

            // 再读应为开
            TweakState after = await engine.ReadAsync(tweak);
            Assert.True(after.IsOn);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task ApplyAsync_Toggle_ReadbackMismatch_ReportsFailure()
    {
        var (engine, registry, dir) = CreateEngine();
        try
        {
            registry.SilentIgnoreKeys.Add(@"SOFTWARE\Win11EasyConfigTest");
            RegistryTweak tweak = MakeToggle();

            ApplyResult result = await engine.ApplyAsync(tweak, TweakValue.On);

            Assert.False(result.Success);
            Assert.Contains("回读不一致", result.Message);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task ApplyAsync_ActionKind_DoesNotReadBack()
    {
        var (engine, _, dir) = CreateEngine();
        try
        {
            var runner = new FakeRunner { ExitCode = 0, Output = "ok" };
            var engineWithRunner = new TweakEngine(
                new TweakContext(new FakeRegistry(), runner, new FakeServices()),
                new SnapshotStore(dir));
            var command = new CommandTweak(
                "test.action", TweakCategory.Tools, "测试命令", "用于测试的动作项", RiskLevel.Low,
                "cmd.exe", "/c echo ok", "执行成功");

            ApplyResult result = await engineWithRunner.ApplyAsync(command, TweakValue.None);

            Assert.True(result.Success);
            Assert.Equal("执行成功", result.Message);
            Assert.False(result.Verified); // 动作项没有回读校验
            Assert.Single(runner.Calls);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task ApplyAsync_SecurityException_IsClassified()
    {
        var (engine, registry, dir) = CreateEngine();
        try
        {
            registry.ThrowingKeys.Add(@"SOFTWARE\Win11EasyConfigTest");
            RegistryTweak tweak = MakeToggle();

            ApplyResult result = await engine.ApplyAsync(tweak, TweakValue.On);

            Assert.False(result.Success);
            Assert.Contains("被安全策略拒绝", result.Message);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task ApplyAsync_InfoCollectorThrow_IsReportedAsFailure()
    {
        var (engine, _, dir) = CreateEngine();
        try
        {
            var info = new InfoTweak(
                "test.info", TweakCategory.Info, "测试信息", "用于测试的只读项",
                (_, _) => throw new InvalidOperationException("采集失败"));

            ApplyResult result = await engine.ApplyAsync(info, TweakValue.None);

            Assert.False(result.Success);
            Assert.Contains("采集失败", result.Message);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task ApplyAsync_WritesSnapshotBeforeFirstWrite()
    {
        var (engine, registry, dir) = CreateEngine();
        try
        {
            registry.SeedInt(RegScope.CurrentUser, @"SOFTWARE\Win11EasyConfigTest", "Enabled", 0);
            RegistryTweak tweak = MakeToggle();

            await engine.ApplyAsync(tweak, TweakValue.On);

            // 快照应已落盘且记录最初值 0（DWord）
            Assert.True(File.Exists(Path.Combine(dir, "test.toggle.snap")));
            IReadOnlyList<SnapshotEntry> entries = engine.Snapshots.Load("test.toggle");
            SnapshotEntry entry = Assert.Single(entries);
            Assert.True(entry.Exists);
            Assert.Equal(RegistryValueKind.DWord, entry.Kind);
            Assert.Equal("0", entry.DecodedValue);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
