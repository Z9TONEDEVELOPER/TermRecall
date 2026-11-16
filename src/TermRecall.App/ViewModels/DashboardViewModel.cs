using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TermRecall.Application.Abstractions;
using TermRecall.Application.DTOs;
using TermRecall.Application.Services;
using TermRecall.Controls;
using TermRecall.Domain.Enums;
using TermRecall.Navigation;
using TermRecall.Services;

namespace TermRecall.ViewModels;

public partial class DashboardViewModel(
    IDashboardService dashboard,
    ISettingsService settings,
    IDemoModeService demo,
    IAppNavigator navigator,
    IClock clock) : ViewModelBase, IRefreshable
{
    private StudyMode _startMode = StudyMode.DueMix;

    public ObservableCollection<ChartPoint> Week { get; } = [];
    public ObservableCollection<string> RecentMastered { get; } = [];
    public ObservableCollection<string> RecentReviewed { get; } = [];

    [ObservableProperty] private string greeting = "TermRecall";
    [ObservableProperty] private string todayText = string.Empty;
    [ObservableProperty] private string libraryCount = "0";
    [ObservableProperty] private string newCount = "0";
    [ObservableProperty] private string learningCount = "0";
    [ObservableProperty] private string masteredCount = "0";
    [ObservableProperty] private string difficultCount = "0";
    [ObservableProperty] private string streakText = "0";
    [ObservableProperty] private string successText = "0%";
    [ObservableProperty] private string goalText = "0 из 0";
    [ObservableProperty] private string goalPercentText = "0%";
    [ObservableProperty] private string goalRemainingText = "Осталось 0";
    [ObservableProperty] private double goalPercent;
    [ObservableProperty] private string heroTitle = "План на сегодня";
    [ObservableProperty] private string heroValue = "0";
    [ObservableProperty] private string heroCaption = string.Empty;
    [ObservableProperty] private string actionText = "К обучению";
    [ObservableProperty] private string overduePlan = "0";
    [ObservableProperty] private string dueTodayPlan = "0";
    [ObservableProperty] private string newPlan = "0";
    [ObservableProperty] private string loadPlan = "0";
    [ObservableProperty] private string planNote = string.Empty;
    [ObservableProperty] private string recommendation = string.Empty;
    [ObservableProperty] private bool showReminder;
    [ObservableProperty] private bool showDemo;
    [ObservableProperty] private bool hasRecentMastered;
    [ObservableProperty] private bool hasRecentReviewed;

    public async Task RefreshAsync()
    {
        ScreenTitle = "Главная";
        ShowDemo = demo.IsDemo;
        var user = await settings.GetAsync(CancellationToken.None);
        var data = await dashboard.GetAsync(CancellationToken.None);
        Greeting = TextFormat.Greeting(clock.UtcNow, clock.TimeZone, user.DisplayName);
        TodayText = TextFormat.LongDate(clock.UtcNow, clock.TimeZone);
        LibraryCount = data.LibraryCount.ToString();
        NewCount = data.NewCount.ToString();
        LearningCount = data.LearningCount.ToString();
        MasteredCount = data.MasteredCount.ToString();
        DifficultCount = data.DifficultCount.ToString();
        StreakText = data.Streak.ToString();
        SuccessText = TextFormat.Percent(data.SuccessPercent);
        GoalText = $"{data.ReviewsToday} из {data.DailyReviewLimit}";
        GoalPercent = data.GoalPercent;
        GoalPercentText = TextFormat.Percent(data.GoalPercent);
        GoalRemainingText = data.GoalRemaining == 0
            ? "Дневная цель повторений выполнена"
            : $"До цели осталось {data.GoalRemaining}";
        ShowReminder = data.ShowReminder;
        ApplyPlan(data);
        Fill(RecentMastered, data.RecentMastered, clock.TimeZone);
        Fill(RecentReviewed, data.RecentReviewed, clock.TimeZone);
        HasRecentMastered = RecentMastered.Count > 0;
        HasRecentReviewed = RecentReviewed.Count > 0;
        Week.Clear();
        foreach (var day in data.LastSevenDays)
        {
            Week.Add(new ChartPoint(TextFormat.Day(day.Date), day.Reviews));
        }
    }

    [RelayCommand]
    private Task StartAsync()
        => _startMode == StudyMode.DueMix && heroIsBrowse
            ? navigator.ShowTabAsync(1)
            : navigator.StartReviewAsync(_startMode, null, false, false);

    private bool heroIsBrowse;

    [RelayCommand]
    private Task OpenSettingsAsync() => navigator.OpenSettingsAsync();

    private void ApplyPlan(DashboardSummary data)
    {
        OverduePlan = data.OverdueCount.ToString();
        DueTodayPlan = data.DueTodayCount.ToString();
        NewPlan = data.NewInNextSession.ToString();
        LoadPlan = data.NextSessionCount.ToString();
        heroIsBrowse = false;

        if (data.OverdueCount > 0)
        {
            _startMode = StudyMode.DueMix;
            HeroTitle = "Просроченные повторения";
            HeroValue = data.OverdueCount.ToString();
            HeroCaption = data.DueTodayCount > 0
                ? $"Ещё {data.DueTodayCount} со сроком именно сегодня. Новые термины в это число не входят."
                : "Это уже изученные карточки, срок которых прошёл. Новые термины сюда не входят.";
            ActionText = "Повторить по сроку";
            PlanNote = data.NextSessionCount < data.OverdueCount + data.DueTodayCount
                ? $"В следующую сессию войдёт {data.NextSessionCount}: часть дневной нормы уже использована."
                : "Просроченные не считаются изученными и не выпадают из очереди.";
            Recommendation = "Сначала закройте просроченное. Новые термины подключатся только если останется место в лимите.";
            return;
        }

        if (data.DueTodayCount > 0)
        {
            _startMode = StudyMode.DueMix;
            HeroTitle = "Повторения на сегодня";
            HeroValue = data.DueTodayCount.ToString();
            HeroCaption = "Просроченных карточек нет. Это срок, который наступил сегодня, без новых терминов.";
            ActionText = "Начать повторение";
            PlanNote = data.NewInNextSession > 0
                ? $"После них в сессию войдут новые термины: {data.NewInNextSession}."
                : "Новые термины в ближайшую сессию не входят.";
            Recommendation = "Повторите карточки со сроком на сегодня. Приложение не просит возвращаться к будущим интервалам.";
            return;
        }

        if (data.NewInNextSession > 0)
        {
            _startMode = StudyMode.NewOnly;
            HeroTitle = "Новые термины";
            HeroValue = data.NewInNextSession.ToString();
            HeroCaption = "Повторять существующие карточки сегодня не нужно. Сессия будет только из новых терминов.";
            ActionText = "Изучить новые";
            PlanNote = "В следующей сессии будут только новые термины.";
            Recommendation = "Можно учить новые термины в пределах дневного лимита. Уже выученные ждут своего интервала.";
            return;
        }

        heroIsBrowse = true;
        _startMode = StudyMode.DueMix;
        HeroTitle = "Повторений по сроку нет";
        HeroValue = "0";
        HeroCaption = data.LimitReached
            ? "Дневная норма уже закрыта. Новая сессия по сроку начнётся после полуночи или сверх лимита."
            : "Нет ни просроченных, ни сегодняшних, ни новых терминов в пределах лимита.";
        ActionText = "Открыть обучение";
        PlanNote = "Пустой план не означает, что библиотека пуста.";
        Recommendation = data.NewCount > 0
            ? "Новые термины есть, но дневной лимит новых на сегодня уже исчерпан."
            : "Можно открыть библиотеку или посмотреть статистику.";
    }

    private static void Fill(ObservableCollection<string> target, IReadOnlyList<RecentTerm> source, TimeZoneInfo zone)
    {
        target.Clear();
        foreach (var item in source)
        {
            target.Add($"{item.Title} · {TextFormat.Status(item.Status)} · {TextFormat.When(item.ReviewedAtUtc, zone)}");
        }
    }
}
