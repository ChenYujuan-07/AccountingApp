using System.Collections.Generic;

namespace AccountingApp.Models;

public class LedgerSummary
{
    public LedgerSummary(
        int entryCount,
        decimal totalIncome,
        decimal totalExpense,
        decimal balance,
        IReadOnlyDictionary<string, decimal> categoryBreakdown)
    {
        EntryCount = entryCount;
        TotalIncome = totalIncome;
        TotalExpense = totalExpense;
        Balance = balance;
        CategoryBreakdown = categoryBreakdown;
    }

    public int EntryCount { get; }
    public decimal TotalIncome { get; }
    public decimal TotalExpense { get; }
    public decimal Balance { get; }
    public IReadOnlyDictionary<string, decimal> CategoryBreakdown { get; }
}

