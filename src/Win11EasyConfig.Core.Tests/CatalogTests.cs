using Win11EasyConfig.Core.Catalog;
using Win11EasyConfig.Core.Models;
using Win11EasyConfig.Core.Tweaks;
using Xunit;

namespace Win11EasyConfig.Core.Tests;

/// <summary>目录数据完整性：全量 66 项、分类项数、ID 唯一、声明字段非空。</summary>
public sealed class CatalogTests
{
    [Fact]
    public void All_ContainsExpectedTotal()
        => Assert.Equal(66, CatalogRegistry.All.Count);

    [Theory]
    [InlineData(TweakCategory.System, 8)]
    [InlineData(TweakCategory.Explorer, 10)]
    [InlineData(TweakCategory.Privacy, 8)]
    [InlineData(TweakCategory.Performance, 8)]
    [InlineData(TweakCategory.Security, 8)]
    [InlineData(TweakCategory.Apps, 8)]
    [InlineData(TweakCategory.Tools, 9)]
    [InlineData(TweakCategory.Info, 7)]
    public void Categories_ContainExpectedCounts(TweakCategory category, int expected)
        => Assert.Equal(expected, CatalogRegistry.InCategory(category).Count);

    [Fact]
    public void All_IdsAreUnique()
    {
        var duplicates = CatalogRegistry.All
            .GroupBy(tweak => tweak.Id, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();

        Assert.True(duplicates.Length == 0, "重复的调整项 ID：" + string.Join(", ", duplicates));
    }

    [Fact]
    public void All_DeclarationsAreComplete()
    {
        foreach (ITweak tweak in CatalogRegistry.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(tweak.Id), $"{tweak.Id}: Id 为空");
            Assert.False(string.IsNullOrWhiteSpace(tweak.Title), $"{tweak.Id}: Title 为空");
            Assert.False(string.IsNullOrWhiteSpace(tweak.Description), $"{tweak.Id}: Description 为空");

            foreach (RegistryTarget target in tweak.Targets)
            {
                Assert.False(string.IsNullOrWhiteSpace(target.KeyPath), $"{tweak.Id}: KeyPath 为空");
                Assert.False(string.IsNullOrWhiteSpace(target.ValueName), $"{tweak.Id}: ValueName 为空");
            }
        }
    }
}
