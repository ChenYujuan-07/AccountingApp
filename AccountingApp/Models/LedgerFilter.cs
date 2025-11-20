using System;

namespace AccountingApp.Models;

public class LedgerFilter
{
    public DateTimeOffset? From { get; set; }
    public DateTimeOffset? To { get; set; }
    public string? Category { get; set; }
    public string? Search { get; set; }
}

