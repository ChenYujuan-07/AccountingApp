using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using AccountingApp.Models;
using AccountingApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AccountingApp.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private readonly ILedgerService _ledgerService;

    public MainWindowViewModel(ILedgerService ledgerService)
    {
        _ledgerService = ledgerService;
    }

    public ObservableCollection<LedgerEntry> Entries { get; } = new();

    [ObservableProperty]
    private string description = string.Empty;

    [ObservableProperty]
    private decimal amount;

    [ObservableProperty]
    private string entryCategory = "General";

    [ObservableProperty]
    private DateTime? occurredOn = DateTime.Now;

    [ObservableProperty]
    private DateTime? filterFrom;

    [ObservableProperty]
    private DateTime? filterTo;

    [ObservableProperty]
    private string? filterCategory;

    [ObservableProperty]
    private string? searchTerm;

    [ObservableProperty]
    private decimal totalIncome;

    [ObservableProperty]
    private decimal totalExpense;

    [ObservableProperty]
    private decimal totalBalance;

    [ObservableProperty]
    private string? lastReportPath;

    [ObservableProperty]
    private string statusMessage = "准备就绪";

    public async Task InitializeAsync()
    {
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task AddTransactionAsync()
    {
        try
        {
            var entry = new LedgerEntry
            {
                Description = Description,
                Amount = Amount,
                Category = EntryCategory,
                RecordedAt = OccurredOn.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(OccurredOn.Value, DateTimeKind.Local))
                    : DateTimeOffset.Now
            };

            await _ledgerService.AddEntryAsync(entry);
            await RefreshAsync();
            ClearEntryForm();
            StatusMessage = "成功添加一条记账记录。";
        }
        catch (Exception ex)
        {
            StatusMessage = $"添加失败：{ex.Message}";
        }
    }

    [RelayCommand]
    private async Task ApplyFilterAsync()
    {
        await RefreshAsync();
        StatusMessage = "筛选已应用。";
    }

    [RelayCommand]
    private async Task ExportReportAsync()
    {
        try
        {
            var filter = BuildFilter();
            var summary = await _ledgerService.GetSummaryAsync(filter);
            var entries = await _ledgerService.GetEntriesAsync(filter);
            var builder = new StringBuilder();
            builder.AppendLine("本地记账报告");
            builder.AppendLine($"生成时间: {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss}");
            builder.AppendLine($"记录数量: {summary.EntryCount}");
            builder.AppendLine($"总收入: {summary.TotalIncome:C}");
            builder.AppendLine($"总支出: {summary.TotalExpense:C}");
            builder.AppendLine($"结余: {summary.Balance:C}");
            builder.AppendLine();
            builder.AppendLine("按分类统计：");
            foreach (var pair in summary.CategoryBreakdown)
            {
                builder.AppendLine($" - {pair.Key}: {pair.Value:C}");
            }

            builder.AppendLine();
            builder.AppendLine("详细记录：");
            foreach (var entry in entries)
            {
                builder.AppendLine($"{entry.RecordedAt:yyyy-MM-dd} {entry.Category} {entry.Description} {entry.Amount:C}");
            }

            var folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "AccountingAppReports");
            Directory.CreateDirectory(folder);
            var filePath = Path.Combine(folder, $"ledger-report-{DateTimeOffset.Now:yyyyMMddHHmmss}.txt");
            await File.WriteAllTextAsync(filePath, builder.ToString());
            LastReportPath = filePath;
            StatusMessage = $"报告已导出：{filePath}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"导出失败：{ex.Message}";
        }
    }

    private async Task RefreshAsync()
    {
        var filter = BuildFilter();
        var entries = await _ledgerService.GetEntriesAsync(filter);
        Entries.Clear();
        foreach (var entry in entries)
        {
            Entries.Add(entry);
        }

        var summary = await _ledgerService.GetSummaryAsync(filter);
        TotalIncome = summary.TotalIncome;
        TotalExpense = summary.TotalExpense;
        TotalBalance = summary.Balance;
    }

    private LedgerFilter BuildFilter()
    {
        return new LedgerFilter
        {
            From = FilterFrom.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(FilterFrom.Value, DateTimeKind.Local)) : null,
            To = FilterTo.HasValue ? new DateTimeOffset(DateTime.SpecifyKind(FilterTo.Value, DateTimeKind.Local)) : null,
            Category = string.IsNullOrWhiteSpace(FilterCategory) ? null : FilterCategory.Trim(),
            Search = string.IsNullOrWhiteSpace(SearchTerm) ? null : SearchTerm.Trim()
        };
    }

    private void ClearEntryForm()
    {
        Description = string.Empty;
        Amount = 0;
        EntryCategory = "General";
        OccurredOn = DateTime.Now;
    }
}