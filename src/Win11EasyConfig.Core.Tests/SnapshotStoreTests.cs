using Microsoft.Win32;
using Win11EasyConfig.Core.Engine;
using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Services;
using Win11EasyConfig.Core.Tweaks;
using Xunit;

namespace Win11EasyConfig.Core.Tests;

/// <summary>快照存储：落盘格式 v2、同名只写一次、缺失值标记、v1 旧格式兼容。</summary>
public sealed class SnapshotStoreTests
{
    private static RegistryTweak MakeToggle() => new(
        "snap.toggle", TweakCategory.System, "快照测试开关", "用于快照测试", RiskLevel.Low,
        RegScope.CurrentUser, @"SOFTWARE\Win11EasyConfigTest", "Enabled", "1", "0");

    [Fact]
    public void Capture_WritesKindAndEncodedValue()
    {
        string dir = NewDir();
        try
        {
            var registry = new FakeRegistry();
            registry.SeedInt(RegScope.CurrentUser, @"SOFTWARE\Win11EasyConfigTest", "Enabled", 0);

            var store = new SnapshotStore(dir);
            store.Capture(MakeToggle(), registry);

            IReadOnlyList<SnapshotEntry> entries = store.Load("snap.toggle");
            SnapshotEntry entry = Assert.Single(entries);
            Assert.Equal(RegScope.CurrentUser, entry.Scope);
            Assert.True(entry.Exists);
            Assert.Equal(RegistryValueKind.DWord, entry.Kind);
            Assert.Equal("0", entry.DecodedValue);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Capture_NeverOverwritesOriginalValue()
    {
        string dir = NewDir();
        try
        {
            var registry = new FakeRegistry();
            registry.SeedInt(RegScope.CurrentUser, @"SOFTWARE\Win11EasyConfigTest", "Enabled", 0);

            var store = new SnapshotStore(dir);
            store.Capture(MakeToggle(), registry);

            // 系统值被改成 1 后再次捕获，快照必须仍是最初的 0
            registry.WriteInt(RegScope.CurrentUser, @"SOFTWARE\Win11EasyConfigTest", "Enabled", 1);
            store.Capture(MakeToggle(), registry);

            Assert.Equal("0", Assert.Single(store.Load("snap.toggle")).DecodedValue);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Capture_MissingValue_MarksNotExists()
    {
        string dir = NewDir();
        try
        {
            var store = new SnapshotStore(dir);
            store.Capture(MakeToggle(), new FakeRegistry()); // 值不存在

            SnapshotEntry entry = Assert.Single(store.Load("snap.toggle"));
            Assert.False(entry.Exists);
            Assert.Null(entry.DecodedValue);
            Assert.Equal(RegistryValueKind.Unknown, entry.Kind);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Capture_StringValue_RecordsStringKind()
    {
        string dir = NewDir();
        try
        {
            var registry = new FakeRegistry();
            registry.SeedString(RegScope.CurrentUser, @"SOFTWARE\Win11EasyConfigTest", "Enabled", "keep");

            var store = new SnapshotStore(dir);
            store.Capture(MakeToggle(), registry);

            SnapshotEntry entry = Assert.Single(store.Load("snap.toggle"));
            Assert.Equal(RegistryValueKind.String, entry.Kind);
            Assert.Equal("keep", entry.DecodedValue);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void Load_ParsesLegacyV1Format()
    {
        string dir = NewDir();
        try
        {
            // v1 格式：无 kind 列（快照面板功能上线前生成的旧文件）
            File.WriteAllText(
                Path.Combine(dir, "legacy.snap"),
                "# legacy\n# scope|key|name|base64(value)\nCurrentUser|SOFTWARE\\Test|Name|" + Convert.ToBase64String("42"u8.ToArray()) + "\n",
                System.Text.Encoding.UTF8);

            var store = new SnapshotStore(dir);
            Assert.Equal(new[] { "legacy" }, store.ListIds());

            SnapshotEntry entry = Assert.Single(store.Load("legacy"));
            Assert.True(entry.Exists);
            Assert.Equal(RegistryValueKind.Unknown, entry.Kind); // 无类型信息
            Assert.Equal("42", entry.DecodedValue);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void ListIds_ReturnsSortedIds()
    {
        string dir = NewDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "b.snap"), "# b\n");
            File.WriteAllText(Path.Combine(dir, "a.snap"), "# a\n");

            Assert.Equal(new[] { "a", "b" }, new SnapshotStore(dir).ListIds());
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static string NewDir()
    {
        string dir = Path.Combine(Path.GetTempPath(), "wec-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }
}
