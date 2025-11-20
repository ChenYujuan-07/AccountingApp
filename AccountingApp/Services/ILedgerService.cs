using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AccountingApp.Models;

namespace AccountingApp.Services;

public interface ILedgerService
{
    Task<LedgerEntry> AddEntryAsync(LedgerEntry entry, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LedgerEntry>> GetEntriesAsync(LedgerFilter? filter = null, CancellationToken cancellationToken = default);
    Task<LedgerSummary> GetSummaryAsync(LedgerFilter? filter = null, CancellationToken cancellationToken = default);
}

