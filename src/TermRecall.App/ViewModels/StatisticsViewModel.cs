using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TermRecall.Application.Abstractions;
using TermRecall.Application.Services;
using TermRecall.Domain.Algorithms;
using TermRecall.Controls;
using TermRecall.Domain.Enums;
using TermRecall.Navigation;
using TermRecall.Services;

namespace TermRecall.ViewModels;

public sealed class CategoryStatRow
{
    public required string Name { get; init; }
    public required string Detail { get; init; }
}

public sealed class CalendarDayRow
{
    public required string Day { get; init; }
    public required string Mark { get; init; }
    public required bool IsToday { get; init; }
    public required bool ShowPlain { get; init; }
    public required bool ShowMuted { get; init; }
}

public sealed class AchievementRow
{
    public required string Title { get; init; }
    public required string Detail { get; init; }
    public required string Status { get; init; }
    public required bool Earned { get; init; }
}

public partial class StatisticsViewModel(IStatisticsService statistics, IProgressService progress, IClock clock, IAppNavigator navigator) : ViewModelBase, IRefreshable
{
    private StatsRange _range = StatsRange.Week;

    public ObservableCollection<ChartPoint> Activity { get; } = [];
    public ObservableCollection<ChartPoint> Mastery { get; } = [];
    public ObservableCollection<LabeledValue> Statuses { get; } = [];
    public ObservableCollection<FilterChip> Ranges { get; } = [];
    public ObservableCollection<CategoryStatRow> Categories { get; } = [];
    public ObservableCollection<CalendarDayRow> CalendarDays { get; } = [];
    public ObservableCollection<AchievementRow> Achievements { get; } = [];

    [ObservableProperty] private string reviewsText = "0";
    [ObservableProperty] private string successCountText = "0";
    [ObservableProperty] private string failCountText = "0";
    [ObservableProperty] private string averageText = "0";
    [ObservableProperty] private string successText = "0%";
    [ObservableProperty] private string masteredText = "0";
    [ObservableProperty] private string learningText = "0";
    [ObservableProperty] private string difficultText = "0";
    [ObservableProperty] private string newText = "0";
    [ObservableProperty] private string intervalText = "0";
    [ObservableProperty] private string effectivenessText = "0";
    [ObservableProperty] private string effectivenessNote = string.Empty;
    [ObservableProperty] private double successShare;
    [ObservableProperty] private string forecast7 = "0";
    [ObservableProperty] private string forecast14 = "0";
    [ObservableProperty] private string forecast30 = "0";
    [ObservableProperty] private bool hasCategories;
    [ObservableProperty] private string monthTitle = string.Empty;
    [ObservableProperty] private string weekTimeText = string.Empty;
    [ObservableProperty] private double weekShare;

    public Task RefreshAsync() => LoadAsync();

    [RelayCommand]
    private void SelectRange(string? key)
    {
        _range = key switch
        {
            "month" => StatsRange.Month,
            "quarter" => StatsRange.Quarter,
            "all" => StatsRange.AllTime,
            _ => StatsRange.Week
        };
        _ = LoadAsync();
    }

    [RelayCommand]
    private Task OpenHistoryAsync() => navigator.OpenHistoryAsync(null);

    private async Task LoadAsync()
    {
        ScreenTitle = "Статистика";
        await LoadProgressAsync();
        var report = await statistics.GetAsync(_range, CancellationToken.None);
        ReviewsText = report.TotalReviews.ToString();
        SuccessCountText = report.SuccessfulReviews.ToString();
        FailCountText = report.FailedReviews.ToString();
        AverageText = TextFormat.Decimal(report.AverageQuality);
        SuccessText = TextFormat.Percent(report.SuccessPercent);
        SuccessShare = report.SuccessPercent;
        MasteredText = report.MasteredTerms.ToString();
        LearningText = report.LearningTerms.ToString();
        DifficultText = report.DifficultTerms.ToString();
        NewText = report.NewTerms.ToString();
        IntervalText = TextFormat.Decimal(report.AverageIntervalDays) + " дн.";
        EffectivenessText = TextFormat.Decimal(report.Effectiveness);
        EffectivenessNote =
            $"Сводный балл, не вероятность вспомнить. Он складывается так: {TextFormat.Decimal(report.WeightSuccess)}·успешность + {TextFormat.Decimal(report.WeightRegularity)}·регулярность + {TextFormat.Decimal(report.WeightMastery)}·доля освоенных. Сейчас регулярность {TextFormat.Percent(report.RegularityPercent)}, доля освоенных {TextFormat.Percent(report.MasteredSharePercent)}. Освоенным считается термин, чей интервал не короче {report.MasteryTargetDays} дн.";
        RebuildRanges();
        Activity.Clear();
        foreach (var point in report.Activity)
        {
            Activity.Add(new ChartPoint(TextFormat.Day(point.Date), point.Reviews));
        }

        Mastery.Clear();
        foreach (var point in report.MasteryTrend)
        {
            Mastery.Add(new ChartPoint(TextFormat.Day(point.Date), point.Reviews));
        }

        var max = Math.Max(1, report.Statuses.Sum(slice => slice.Count));
        Statuses.Clear();
        foreach (var slice in report.Statuses)
        {
            Statuses.Add(new LabeledValue(TextFormat.Status(slice.Status), slice.Count.ToString(), slice.Count * 100d / max));
        }

        Categories.Clear();
        foreach (var study in report.Categories)
        {
            var reviews = study.Reviews == 0
                ? "повторений в этом периоде нет"
                : $"повторений {study.Reviews}, успешных {TextFormat.Percent(LearningAnalytics.SuccessPercent(study.Successful, study.Reviews))}";
            Categories.Add(new CategoryStatRow
            {
                Name = study.Name,
                Detail = $"терминов {study.Terms}, {reviews}"
            });
        }

        HasCategories = Categories.Count > 0;
        Forecast7 = report.Forecast.Days7.ToString();
        Forecast14 = report.Forecast.Days14.ToString();
        Forecast30 = report.Forecast.Days30.ToString();
    }

    private async Task LoadProgressAsync()
    {
        var snapshot = await progress.GetAsync(CancellationToken.None);
        MonthTitle = snapshot.MonthTitle;
        CalendarDays.Clear();
        foreach (var cell in snapshot.Calendar)
        {
            CalendarDays.Add(new CalendarDayRow
            {
                Day = cell.Date.Day.ToString(),
                Mark = cell.Reviews > 0 ? "●" : string.Empty,
                IsToday = cell.IsToday,
                ShowPlain = cell.InFocusMonth && !cell.IsToday,
                ShowMuted = !cell.InFocusMonth
            });
        }

        WeekShare = snapshot.WeekGoalMinutes <= 0
            ? 0
            : Math.Min(100, snapshot.WeekMinutes * 100d / snapshot.WeekGoalMinutes);
        WeekTimeText = snapshot.WeekGoalMinutes <= 0
            ? $"На этой неделе {snapshot.WeekMinutes} мин. Цель не задана."
            : $"На этой неделе {snapshot.WeekMinutes} из {snapshot.WeekGoalMinutes} мин.";

        Achievements.Clear();
        foreach (var card in snapshot.Achievements)
        {
            Achievements.Add(new AchievementRow
            {
                Title = card.Title,
                Detail = card.Requirement,
                Earned = card.AwardedAtUtc is not null,
                Status = card.AwardedAtUtc is DateTime awarded
                    ? "Получено " + TextFormat.When(awarded, clock.TimeZone)
                    : "Пока нет"
            });
        }
    }

    private void RebuildRanges()
    {
        var selected = _range switch
        {
            StatsRange.Month => "month",
            StatsRange.Quarter => "quarter",
            StatsRange.AllTime => "all",
            _ => "week"
        };
        Ranges.Clear();
        Ranges.Add(new FilterChip { Key = "week", Label = "Неделя", Selected = selected == "week" });
        Ranges.Add(new FilterChip { Key = "month", Label = "Месяц", Selected = selected == "month" });
        Ranges.Add(new FilterChip { Key = "quarter", Label = "90 дней", Selected = selected == "quarter" });
        Ranges.Add(new FilterChip { Key = "all", Label = "Всё время", Selected = selected == "all" });
    }
}
