using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using AccountingApp.Models;
using AccountingApp.Services;
using Xunit;

namespace AccountingApp.Tests.Services;

public sealed class LocalLedgerStorageTests
{
    [Fact]
    public async Task LoadAsync_ReturnsEmptyList_WhenFileMissing()
    {
        using var ctx = TempStorageContext.Create();

        var result = await ctx.Storage.LoadAsync();

        Assert.Empty(result);
        Assert.False(File.Exists(ctx.FilePath));
    }

    [Fact]
    public async Task LoadAsync_ReturnsEmptyList_WhenJsonIsInvalid()
    {
        using var ctx = TempStorageContext.Create();
        await File.WriteAllTextAsync(ctx.FilePath, "{not-json");

        var result = await ctx.Storage.LoadAsync();

        Assert.Empty(result);
    }

    [Fact]
    public async Task SaveAsync_WritesCamelCaseJson_AndLoadReadsBack()
    {
        using var ctx = TempStorageContext.Create();
        var now = DateTimeOffset.UtcNow;
        var entries = new[]
        {
            new LedgerEntry
            {
                Id = Guid.NewGuid(),
                Description = "工资",
                Category = "收入",
                Amount = 1000m,
                RecordedAt = now
            }
        };

        await ctx.Storage.SaveAsync(entries);
        var savedJson = await File.ReadAllTextAsync(ctx.FilePath);
        Assert.Contains("\"description\"", savedJson);
        Assert.Contains("\"category\"", savedJson);

        var reloaded = await ctx.Storage.LoadAsync();
        var entry = Assert.Single(reloaded);
        Assert.Equal("工资", entry.Description);
        Assert.Equal("收入", entry.Category);
        Assert.Equal(1000m, entry.Amount);
        Assert.Equal(now, entry.RecordedAt);
    }

    [Fact]
    public async Task SaveAsync_AcceptsNullEnumerable_ViaInterfaceImplementation()
    {
        using var ctx = TempStorageContext.Create();
        ILocalLedgerStorage storage = ctx.Storage;

        await storage.SaveAsync(null!);

        Assert.True(File.Exists(ctx.FilePath));
        var savedJson = await File.ReadAllTextAsync(ctx.FilePath);
        Assert.Equal("[]", JsonDocument.Parse(savedJson).RootElement.GetRawText());
    }

    [Fact]
    public async Task SaveAsync_SwallowsIOErrors_AndDoesNotThrow()
    {
        using var ctx = TempStorageContext.Create();
        using var lockStream = new FileStream(
            ctx.FilePath,
            FileMode.Create,
            FileAccess.ReadWrite,
            FileShare.None);

        var entries = Enumerable.Range(0, 1).Select(i => new LedgerEntry
        {
            Description = $"条目{i}",
            Amount = i,
            RecordedAt = DateTimeOffset.UtcNow
        });

        await ctx.Storage.SaveAsync(entries);

        // 文件保持为空，因为写入失败
        lockStream.Dispose();
        Assert.Equal(0, new FileInfo(ctx.FilePath).Length);
    }

    private sealed class TempStorageContext : IDisposable
    {
        private TempStorageContext(string directory)
        {
            BaseDirectory = directory;
            Storage = new LocalLedgerStorage(directory);
            FilePath = Path.Combine(directory, "ledger.json");
        }

        public LocalLedgerStorage Storage { get; }
        public string BaseDirectory { get; }
        public string FilePath { get; }

        public static TempStorageContext Create()
        {
            var root = Path.Combine(Path.GetTempPath(), "AccountingApp.LocalLedgerStorageTests");
            Directory.CreateDirectory(root);
            var directory = Path.Combine(root, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return new TempStorageContext(directory);
        }

        public void Dispose()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    File.SetAttributes(FilePath, FileAttributes.Normal);
                }

                if (Directory.Exists(BaseDirectory))
                {
                    System.IO.Directory.Delete(BaseDirectory, true);
                }
            }
            catch
            {
                // 清理失败不应该影响测试
            }
        }
    }
}