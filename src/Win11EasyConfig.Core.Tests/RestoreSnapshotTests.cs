using Microsoft.Win32;
using Win11EasyConfig.Core.Abstractions;
using Win11EasyConfig.Core.Engine;
using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Services;
using Win11EasyConfig.Core.Tweaks;
using Xunit;

namespace Win11EasyConfig.Core.Tests;

/// <summary>快照还原：DWORD 按类型写回、缺失值删除、旧格式字符串写回、部分失败可见。</summary>
public sealed class RestoreSnapshotTests
{
    private const string KeyPath = @"SOFTWARE\Win11EasyConfigTest";

    private static (TweakEngine Engine, FakeRegistry Registry, string Dir) CreateEngine()
    {
        string dir = Path.Combine(Path.GetTempPath(), "wec-tests-" + Guid.NewGuid().ToString("N"));
        var registry = new FakeRegistry();
        var engine = new TweakEngine(
            new TweakContext(registry, new FakeRunner(), new FakeServices()),
            new SnapshotStore(dir));
        return (engine, registry, dir);
    }

    [Fact]
    public void Restore_DwordValue_RestoresOriginalWithKind()
    {
        var (engine, registry, dir) = CreateEngine();
        try
        {
            registry.SeedInt(RegScope.CurrentUser, KeyPath, "Enabled", 0);
            engine.Snapshots.Capture(MakeToggle(), registry);

            registry.WriteInt(RegScope.CurrentUser, KeyPath, "Enabled", 1); // 模拟用户改成 1
            RestoreResult result = engine.RestoreSnapshot("test.toggle");

            Assert.True(result.Success);
            Assert.Equal(1, result.RestoredCount);
            Assert.Equal(0, registry.PeekInt(RegScope.CurrentUser, KeyPath, "Enabled"));
            Assert.Equal(RegistryValueKind.DWord, registry.ReadValueKind(RegScope.CurrentUser, KeyPath, "Enabled"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Restore_ValueOriginallyMissing_DeletesIt()
    {
        var (engine, registry, dir) = CreateEngine();
        try
        {
            engine.Snapshots.Capture(MakeToggle(), registry); // 原值不存在
            registry.SeedInt(RegScope.CurrentUser, KeyPath, "Enabled", 1); // 用户写入 1

            RestoreResult result = engine.RestoreSnapshot("test.toggle");

            Assert.True(result.Success);
            Assert.False(registry.ValueExists(RegScope.CurrentUser, KeyPath, "Enabled"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Restore_LegacySnapshot_WritesStringBack()
    {
        var (engine, registry, dir) = CreateEngine();
        try
        {
            // 手工放置 v1 快照（无 kind 列），数值内容按字符串还原
            File.WriteAllText(
                Path.Combine(dir, "legacy.snap"),
                "# legacy\nCurrentUser|" + KeyPath + "|Name|" + Convert.ToBase64String("42"u8.ToArray()) + "\n");

            RestoreResult result = engine.RestoreSnapshot("legacy");

            Assert.True(result.Success);
            Assert.Equal("42", registry.PeekString(RegScope.CurrentUser, KeyPath, "Name"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Restore_PartialFailure_ReportsDetails()
    {
        var (engine, registry, dir) = CreateEngine();
        try
        {
            // 复合项：两个子键，其一还原时必然抛安全异常
            var locked = new RegistryTweak(
                "test.locked", TweakCategory.System, "锁定项", "还原必失败", RiskLevel.Low,
                RegScope.CurrentUser, KeyPath + "Locked", "Enabled", "1", "0");
            var composite = new CompositeTweak(
                "test.combo", TweakCategory.System, "组合项", "两个子项", RiskLevel.Low,
                MakeToggle(), locked);

            registry.SeedInt(RegScope.CurrentUser, KeyPath, "Enabled", 0);
            registry.SeedInt(RegScope.CurrentUser, KeyPath + "Locked", "Enabled", 0);
            registry.ThrowingKeys.Add(KeyPath + "Locked"); // 仅拦截后续普通写入

            engine.Snapshots.Capture(composite, registry);
            registry.SeedInt(RegScope.CurrentUser, KeyPath, "Enabled", 1); // Seed 绕过注入，模拟用户改值
            registry.SeedInt(RegScope.CurrentUser, KeyPath + "Locked", "Enabled", 1);

            RestoreResult result = engine.RestoreSnapshot("test.combo");

            // 一个成功一个失败：计数与失败明细都要可见
            Assert.Equal(1, result.RestoredCount);
            Assert.Contains("失败", result.Message);
            Assert.Contains("Locked", result.Message);
            Assert.Equal(0, registry.PeekInt(RegScope.CurrentUser, KeyPath, "Enabled")); // 可还原项已回到原值
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Restore_MissingSnapshot_ReturnsFailure()
    {
        var (engine, _, dir) = CreateEngine();
        try
        {
            RestoreResult result = engine.RestoreSnapshot("no-such-id");
            Assert.False(result.Success);
            Assert.Contains("快照不存在", result.Message);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Restore_KeepsSnapshotFileForRepeat()
    {
        var (engine, registry, dir) = CreateEngine();
        try
        {
            registry.SeedInt(RegScope.CurrentUser, KeyPath, "Enabled", 0);
            engine.Snapshots.Capture(MakeToggle(), registry);
            registry.WriteInt(RegScope.CurrentUser, KeyPath, "Enabled", 1);

            engine.RestoreSnapshot("test.toggle");
            registry.WriteInt(RegScope.CurrentUser, KeyPath, "Enabled", 1);
            engine.RestoreSnapshot("test.toggle"); // 可反复还原

            Assert.Equal(0, registry.PeekInt(RegScope.CurrentUser, KeyPath, "Enabled"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static RegistryTweak MakeToggle() => new(
        "test.toggle", TweakCategory.System, "测试开关", "用于还原测试", RiskLevel.Low,
        RegScope.CurrentUser, KeyPath, "Enabled", "1", "0");
}
