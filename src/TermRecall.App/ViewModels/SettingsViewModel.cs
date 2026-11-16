using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TermRecall.Application.Abstractions;
using TermRecall.Application.Exceptions;
using TermRecall.Application.Services;
using TermRecall.Domain.Entities;
using TermRecall.Domain.Enums;
using TermRecall.Hosting;
using TermRecall.Infrastructure.Seeding;
using TermRecall.Navigation;
using TermRecall.Services;

namespace TermRecall.ViewModels;

public sealed class ThemeOption
{
    public required ThemePreference Value { get; init; }
    public required string Label { get; init; }
    public override string ToString() => Label;
}

public partial class SettingsViewModel(
    ISettingsService settings,
    ILibraryExchange exchange,
    IBackupService backup,
    IDashboardService dashboard,
    IStatisticsService statistics,
    IProgressService progress,
    IDemoModeService demo,
    IDocumentPicker picker,
    IAppNavigator navigator) : ViewModelBase
{
    public IReadOnlyList<ThemeOption> Themes { get; } =
    [
        new ThemeOption { Value = ThemePreference.System, Label = "Как в системе" },
        new ThemeOption { Value = ThemePreference.Light, Label = "Светлая" },
        new ThemeOption { Value = ThemePreference.Dark, Label = "Тёмная" }
    ];

    [ObservableProperty] private string displayName = string.Empty;
    [ObservableProperty] private ThemeOption? selectedTheme;
    [ObservableProperty] private decimal dailyReviewLimit = 40;
    [ObservableProperty] private decimal dailyNewTerms = 10;
    [ObservableProperty] private decimal masteryTarget = 21;
    [ObservableProperty] private decimal weeklyMinutes = 60;
    [ObservableProperty] private bool reminderEnabled = true;
    [ObservableProperty] private TimeSpan? reminderTime = new TimeSpan(19, 0, 0);
    [ObservableProperty] private bool includeNewTerms = true;
    [ObservableProperty] private decimal weightSuccess = 0.5m;
    [ObservableProperty] private decimal weightRegularity = 0.2m;
    [ObservableProperty] private decimal weightMastery = 0.3m;
    [ObservableProperty] private string error = string.Empty;
    [ObservableProperty] private string about = "TermRecall 1.0\nИнтервальное повторение профессиональной терминологии.\nАлгоритм SM-2, локальная база SQLite, без обязательного интернета.";
    [ObservableProperty] private string demoText = string.Empty;

    public async Task LoadAsync()
    {
        ScreenTitle = "Настройки";
        Error = string.Empty;
        var current = await settings.GetAsync(CancellationToken.None);
        DisplayName = current.DisplayName;
        SelectedTheme = Themes.First(option => option.Value == current.Theme);
        DailyReviewLimit = current.DailyReviewLimit;
        DailyNewTerms = current.DailyNewTermsLimit;
        MasteryTarget = current.MasteryTargetDays;
        WeeklyMinutes = current.WeeklyMinutesGoal;
        ReminderEnabled = current.ReminderEnabled;
        ReminderTime = current.ReminderTime;
        IncludeNewTerms = current.IncludeNewTerms;
        WeightSuccess = (decimal)current.WeightSuccess;
        WeightRegularity = (decimal)current.WeightRegularity;
        WeightMastery = (decimal)current.WeightMastery;
        await RefreshDemoAsync();
    }

    private async Task RefreshDemoAsync()
    {
        var info = await demo.InfoAsync(CancellationToken.None);
        DemoText = (info.Active ? "Сейчас открыта демонстрационная база. " : "Сейчас открыта пользовательская база. ") + info.Summary;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            var saved = await settings.SaveAsync(Build(), CancellationToken.None);
            ThemeManager.Apply(saved.Theme);
            navigator.Notify("Настройки сохранены");
            Error = string.Empty;
        }
        catch (ValidationException exception)
        {
            Error = exception.Message;
        }
    }

    [RelayCommand]
    private async Task ExportCsvAsync()
    {
        var csv = await exchange.ExportCsvAsync(CancellationToken.None);
        if (await picker.SaveTextAsync("termrecall.csv", csv, CancellationToken.None))
        {
            navigator.Notify("Библиотека выгружена в CSV");
        }
    }

    [RelayCommand]
    private async Task ExportPdfAsync()
    {
        var summary = await dashboard.GetAsync(CancellationToken.None);
        var week = await statistics.GetAsync(StatsRange.Week, CancellationToken.None);
        var snapshot = await progress.GetAsync(CancellationToken.None);
        var bytes = PdfReport.FromText(StudyReport.Text(summary, week, snapshot));
        if (await picker.SaveBytesAsync("termrecall-report.pdf", bytes, CancellationToken.None))
        {
            navigator.Notify("PDF-отчёт сохранён");
        }
    }

    [RelayCommand]
    private async Task ExportJsonAsync()
    {
        var json = await exchange.ExportJsonAsync(CancellationToken.None);
        if (await picker.SaveTextAsync("termrecall.json", json, CancellationToken.None))
        {
            navigator.Notify("Библиотека выгружена в JSON");
        }
    }

    [RelayCommand]
    private async Task ImportAsync()
    {
        var text = await picker.OpenTextAsync(CancellationToken.None);
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        try
        {
            var result = text.TrimStart().StartsWith('{')
                ? await exchange.ImportJsonAsync(text, CancellationToken.None)
                : await exchange.ImportCsvAsync(text, CancellationToken.None);
            navigator.Notify($"Добавлено {result.Added}, пропущено {result.Skipped}");
            if (result.Errors.Count > 0)
            {
                Error = string.Join(" ", result.Errors.Take(3));
            }
        }
        catch (ValidationException exception)
        {
            Error = exception.Message;
        }
    }

    [RelayCommand]
    private async Task BackupAsync()
    {
        var bytes = await backup.CreateBackupAsync(CancellationToken.None);
        if (await picker.SaveBytesAsync("termrecall-backup.db", bytes, CancellationToken.None))
        {
            navigator.Notify("Резервная копия сохранена");
        }
    }

    [RelayCommand]
    private async Task RestoreAsync()
    {
        var confirmed = await navigator.ConfirmAsync("Восстановить данные?", "Текущая библиотека будет заменена содержимым копии.", "Восстановить", true);
        if (!confirmed)
        {
            return;
        }

        var bytes = await picker.OpenBytesAsync(CancellationToken.None);
        if (bytes is null || bytes.Length == 0)
        {
            return;
        }

        try
        {
            await using var stream = new MemoryStream(bytes);
            await backup.RestoreAsync(stream, CancellationToken.None);
            navigator.Notify("Данные восстановлены");
            navigator.ShowTab(0);
        }
        catch (Exception exception)
        {
            Error = "Не удалось восстановить копию. " + exception.Message;
        }
    }

    [RelayCommand]
    private async Task OpenDemoAsync()
    {
        var confirmed = await navigator.ConfirmAsync(
            "Открыть демонстрационную базу?",
            "Пользовательский файл не изменится. Приложение переключится на отдельную демобазу.",
            "Открыть",
            false);
        if (!confirmed)
        {
            return;
        }

        await SwitchAsync(async () =>
        {
            await demo.CreateAsync(CancellationToken.None);
            DataProfiles.Set(DataProfiles.DemoName);
        });
    }

    [RelayCommand]
    private async Task RecreateDemoAsync()
    {
        var confirmed = await navigator.ConfirmAsync(
            "Пересоздать демонстрационные данные?",
            "Демонстрационный файл будет собран заново через SM-2. Пользовательская база не изменится.",
            "Пересоздать",
            true);
        if (!confirmed)
        {
            return;
        }

        await SwitchAsync(async () =>
        {
            await demo.RecreateAsync(CancellationToken.None);
            DataProfiles.Set(DataProfiles.DemoName);
        });
    }

    [RelayCommand]
    private async Task DeleteDemoAsync()
    {
        var confirmed = await navigator.ConfirmAsync(
            "Удалить демонстрационные данные?",
            "Будет удалён только файл демобазы. Пользовательская база останется.",
            "Удалить демобазу",
            true);
        if (!confirmed)
        {
            return;
        }

        await SwitchAsync(async () =>
        {
            await demo.DeleteAsync(CancellationToken.None);
            DataProfiles.Set(DataProfiles.UserName);
        });
    }

    [RelayCommand]
    private async Task UseUserAsync()
    {
        var confirmed = await navigator.ConfirmAsync(
            "Вернуться к своей базе?",
            "Демонстрационный файл не удалится. Откроется пользовательская база.",
            "Открыть свою базу",
            false);
        if (!confirmed)
        {
            return;
        }

        await SwitchAsync(() =>
        {
            DataProfiles.Set(DataProfiles.UserName);
            return Task.CompletedTask;
        });
    }

    private async Task SwitchAsync(Func<Task> action)
    {
        AppHost.Release();
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            DataProfiles.Set(DataProfiles.UserName);
            Error = exception.Message;
        }
        finally
        {
            AppHost.Start();
            AppHost.BindShell();
        }
    }

    [RelayCommand]
    private async Task ResetAsync()
    {
        var confirmed = await navigator.ConfirmAsync(
            "Сбросить статистику?",
            "История повторений и выданные достижения будут удалены, а сроки терминов вернутся к начальным. Сами термины останутся.",
            "Сбросить",
            true);
        if (!confirmed)
        {
            return;
        }

        await settings.ResetStatisticsAsync(CancellationToken.None);
        navigator.Notify("Статистика сброшена");
    }

    private UserSettings Build() => new()
    {
        DisplayName = DisplayName,
        Theme = SelectedTheme?.Value ?? ThemePreference.System,
        DailyReviewLimit = (int)DailyReviewLimit,
        DailyNewTermsLimit = (int)DailyNewTerms,
        MasteryTargetDays = (int)MasteryTarget,
        WeeklyMinutesGoal = (int)WeeklyMinutes,
        ReminderEnabled = ReminderEnabled,
        ReminderTime = ReminderTime ?? new TimeSpan(19, 0, 0),
        IncludeNewTerms = IncludeNewTerms,
        WeightSuccess = (double)WeightSuccess,
        WeightRegularity = (double)WeightRegularity,
        WeightMastery = (double)WeightMastery
    };
}
