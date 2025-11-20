using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AccountingApp.Models;

namespace AccountingApp.Services;

public interface ILocalLedgerStorage
{
    Task<IList<LedgerEntry>> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(IEnumerable<LedgerEntry> entries, CancellationToken cancellationToken = default);
}

