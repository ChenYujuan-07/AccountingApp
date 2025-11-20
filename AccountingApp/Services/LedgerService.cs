using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AccountingApp.Models;

namespace AccountingApp.Services;

public sealed class LedgerService : ILedgerService
{
    private readonly ILocalLedgerStorage _storage;

    public LedgerService(ILocalLedgerStorage storage)
    {
        _storage = storage;
    }

    public async Task<LedgerEntry> AddEntryAsync(LedgerEntry entry, CancellationToken cancellationToken = default)
    {
        if (entry is null)
        {
            throw new ArgumentNullException(nameof(entry));
        }

        if (entry.Amount == 0)
        {
            throw new ArgumentException("Amount cannot be zero.", nameof(entry));
        }

        if (string.IsNullOrWhiteSpace(entry.Description))
        {
            throw new ArgumentException("Description is required.", nameof(entry));
        }

        var normalized = NormalizeEntry(entry);
        var entries = await _storage.LoadAsync(cancellationToken).ConfigureAwait(false);
        entries.Add(normalized);
        await _storage.SaveAsync(entries, cancellationToken).ConfigureAwait(false);

        return normalized;
    }

    public async Task<IReadOnlyList<LedgerEntry>> GetEntriesAsync(
        LedgerFilter? filter = null,
        CancellationToken cancellationToken = default)
    {
        var entries = await _storage.LoadAsync(cancellationToken).ConfigureAwait(false);
        var query = ApplyFilter(entries, filter);

        return query
            .OrderByDescending(x => x.RecordedAt)
            .ToList();
    }

    public async Task<LedgerSummary> GetSummaryAsync(
        LedgerFilter? filter = null,
        CancellationToken cancellationToken = default)
    {
        var entries = await GetEntriesAsync(filter, cancellationToken).ConfigureAwait(false);
        var totalIncome = entries.Where(e => e.Amount > 0).Sum(e => e.Amount);
        var totalExpense = entries.Where(e => e.Amount < 0).Sum(e => Math.Abs(e.Amount));
        var balance = totalIncome - totalExpense;
        var categoryBreakdown = entries
            .GroupBy(e => e.Category)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(e => e.Amount));

        return new LedgerSummary(entries.Count, totalIncome, totalExpense, balance, categoryBreakdown);
    }

    private static IEnumerable<LedgerEntry> ApplyFilter(IEnumerable<LedgerEntry> entries, LedgerFilter? filter)
    {
        if (filter is null)
        {
            return entries;
        }

        var query = entries;

        if (filter.From is { } from)
        {
            query = query.Where(entry => entry.RecordedAt >= from);
        }

        if (filter.To is { } to)
        {
            query = query.Where(entry => entry.RecordedAt <= to);
        }

        if (!string.IsNullOrWhiteSpace(filter.Category))
        {
            query = query.Where(entry =>
                string.Equals(entry.Category, filter.Category, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            query = query.Where(entry =>
                CultureInfo.CurrentCulture.CompareInfo.IndexOf(
                    entry.Description,
                    filter.Search,
                    CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0);
        }

        return query;
    }

    private static LedgerEntry NormalizeEntry(LedgerEntry entry)
    {
        return new LedgerEntry
        {
            Id = entry.Id == Guid.Empty ? Guid.NewGuid() : entry.Id,
            Amount = entry.Amount,
            Category = string.IsNullOrWhiteSpace(entry.Category) ? "General" : entry.Category.Trim(),
            Description = entry.Description.Trim(),
            RecordedAt = entry.RecordedAt == default ? DateTimeOffset.Now : entry.RecordedAt
        };
    }
}

