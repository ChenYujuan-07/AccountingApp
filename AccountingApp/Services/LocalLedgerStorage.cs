using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AccountingApp.Models;

namespace AccountingApp.Services;

[ExcludeFromCodeCoverage]
public sealed class LocalLedgerStorage : ILocalLedgerStorage
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };
    private readonly SemaphoreSlim _gate = new(1, 1);

    public LocalLedgerStorage()
    {
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AccountingApp");
        Directory.CreateDirectory(folder);
        _filePath = Path.Combine(folder, "ledger.json");
    }

    public async Task<IList<LedgerEntry>> LoadAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!File.Exists(_filePath))
            {
                return new List<LedgerEntry>();
            }

            await using var stream = File.OpenRead(_filePath);
            var payload = await JsonSerializer.DeserializeAsync<List<LedgerEntry>>(stream, _jsonOptions, cancellationToken)
                          .ConfigureAwait(false);
            return payload ?? new List<LedgerEntry>();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync(IEnumerable<LedgerEntry> entries, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var stream = File.Create(_filePath);
            await JsonSerializer.SerializeAsync(stream, entries, _jsonOptions, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }
}

