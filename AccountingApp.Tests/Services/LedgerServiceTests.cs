using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AccountingApp.Models;
using AccountingApp.Services;
using Moq;
using Xunit;

namespace AccountingApp.Tests.Services;

#nullable enable

public class LedgerServiceTests
{
    private readonly Mock<ILocalLedgerStorage> _storageMock = new(MockBehavior.Strict);
    private readonly LedgerService _sut;

    public LedgerServiceTests()
    {
        _sut = new LedgerService(_storageMock.Object);
    }

    [Fact]
    public async Task AddEntryAsync_NormalizesAndPersistsEntry()
    {
        // Arrange
        _storageMock
            .Setup(s => s.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<LedgerEntry>());

        IList<LedgerEntry>? persistedEntries = null;
        _storageMock
            .Setup(s => s.SaveAsync(It.IsAny<IEnumerable<LedgerEntry>>(), It.IsAny<CancellationToken>()))
            .Callback<IEnumerable<LedgerEntry>, CancellationToken>((entries, _) => persistedEntries = entries.ToList())
            .Returns(Task.CompletedTask);

        var entry = new LedgerEntry
        {
            Id = Guid.Empty,
            Description = "  晚餐 ",
            Amount = 128.5m,
            Category = "",
            RecordedAt = default
        };

        // Act
        var result = await _sut.AddEntryAsync(entry);

        // Assert
        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("晚餐", result.Description);
        Assert.Equal("General", result.Category);
        Assert.True(result.RecordedAt > DateTimeOffset.MinValue);
        Assert.NotNull(persistedEntries);
        Assert.Single(persistedEntries!);

        _storageMock.VerifyAll();
    }

    [Fact]
    public async Task AddEntryAsync_ThrowsWhenAmountIsZero()
    {
        // Arrange
        var entry = new LedgerEntry
        {
            Description = "无效",
            Amount = 0m
        };

        // Act + Assert
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.AddEntryAsync(entry));
    }

    [Fact]
    public async Task GetEntriesAsync_AppliesFullFilter()
    {
        // Arrange
        var entries = new List<LedgerEntry>
        {
            new() { Description = "午餐", Category = "餐饮", Amount = -30, RecordedAt = new DateTimeOffset(2024, 4, 1, 12, 0, 0, TimeSpan.Zero) },
            new() { Description = "交通", Category = "出行", Amount = -15, RecordedAt = new DateTimeOffset(2024, 4, 2, 8, 0, 0, TimeSpan.Zero) },
            new() { Description = "晚餐", Category = "餐饮", Amount = -50, RecordedAt = new DateTimeOffset(2024, 5, 2, 18, 0, 0, TimeSpan.Zero) }
        };

        _storageMock
            .Setup(s => s.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => Clone(entries));

        var filter = new LedgerFilter
        {
            From = new DateTimeOffset(new DateTime(2024, 4, 1)),
            To = new DateTimeOffset(new DateTime(2024, 4, 30)),
            Category = "餐饮",
            Search = "午"
        };

        // Act
        var result = await _sut.GetEntriesAsync(filter);

        // Assert
        Assert.Single(result);
        Assert.Equal("午餐", result[0].Description);

        _storageMock.Verify(s => s.LoadAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetSummaryAsync_ComputesAggregatesForAllEntries()
    {
        // Arrange
        var entries = new List<LedgerEntry>
        {
            new() { Description = "工资", Category = "收入", Amount = 1000m, RecordedAt = DateTimeOffset.Now },
            new() { Description = "房租", Category = "生活", Amount = -600m, RecordedAt = DateTimeOffset.Now },
            new() { Description = "其他", Category = "生活", Amount = -100m, RecordedAt = DateTimeOffset.Now }
        };

        _storageMock
            .Setup(s => s.LoadAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => Clone(entries));

        // Act
        var summary = await _sut.GetSummaryAsync();

        // Assert
        Assert.Equal(1000m, summary.TotalIncome);
        Assert.Equal(700m, summary.TotalExpense);
        Assert.Equal(300m, summary.Balance);
        Assert.Equal(3, summary.EntryCount);
        Assert.True(summary.CategoryBreakdown.ContainsKey("生活"));

        _storageMock.Verify(s => s.LoadAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    private static IList<LedgerEntry> Clone(IEnumerable<LedgerEntry> entries)
    {
        return entries
            .Select(e => new LedgerEntry
            {
                Id = e.Id,
                Description = e.Description,
                Amount = e.Amount,
                Category = e.Category,
                RecordedAt = e.RecordedAt
            })
            .ToList();
    }
}

