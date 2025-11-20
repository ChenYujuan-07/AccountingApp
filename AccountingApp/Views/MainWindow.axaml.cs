using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AccountingApp.Models;
using AccountingApp.Services;
using AccountingApp.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace AccountingApp.Views;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;

    public MainWindow()
        : this(CreateViewModel())
    {
    }

    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        Opened += async (_, _) => await _viewModel.InitializeAsync();
    }

    private static MainWindowViewModel CreateViewModel()
    {
        if (Design.IsDesignMode)
        {
            return new MainWindowViewModel(new DesignLedgerService());
        }

        if (App.Services is null)
        {
            throw new InvalidOperationException("依赖注入容器尚未初始化。");
        }

        return App.Services.GetRequiredService<MainWindowViewModel>();
    }

    private sealed class DesignLedgerService : ILedgerService
    {
        private readonly List<LedgerEntry> _entries = new()
        {
            new LedgerEntry { Description = "示例收入", Amount = 1200m, Category = "收入" },
            new LedgerEntry { Description = "示例支出", Amount = -300m, Category = "日常" }
        };

        public Task<LedgerEntry> AddEntryAsync(LedgerEntry entry, CancellationToken cancellationToken = default)
            => Task.FromResult(entry);

        public Task<IReadOnlyList<LedgerEntry>> GetEntriesAsync(LedgerFilter? filter = null, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<LedgerEntry>>(_entries);

        public Task<LedgerSummary> GetSummaryAsync(LedgerFilter? filter = null, CancellationToken cancellationToken = default)
        {
            var income = _entries.Where(e => e.Amount > 0).Sum(e => e.Amount);
            var expense = _entries.Where(e => e.Amount < 0).Sum(e => Math.Abs(e.Amount));
            var summary = new LedgerSummary(_entries.Count, income, expense, income - expense, new Dictionary<string, decimal>
            {
                ["收入"] = income,
                ["日常"] = -expense
            });
            return Task.FromResult(summary);
        }
    }
}