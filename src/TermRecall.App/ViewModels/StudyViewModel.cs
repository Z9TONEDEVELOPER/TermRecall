using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TermRecall.Application.Abstractions;
using TermRecall.Application.Services;
using TermRecall.Domain.Algorithms;
using TermRecall.Domain.Entities;
using TermRecall.Domain.Enums;
using TermRecall.Navigation;
using TermRecall.Services;

namespace TermRecall.ViewModels;

public sealed class DeckStudyRow
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required string Detail { get; init; }
}

public partial class StudyViewModel(
    IDashboardService dashboard,
    IDeckService decks,
    ITermService terms,
    IReviewService reviews,
    ISettingsService settings,
    StudySessionState session,
    IAppNavigator navigator,
    IClock clock) : ViewModelBase, IRefreshable
{
    public ObservableCollection<DeckStudyRow> DeckRows { get; } = [];

    [ObservableProperty] private string dueText = "0";
    [ObservableProperty] private string overdueText = "0";
    [ObservableProperty] private string newText = "0";
    [ObservableProperty] private string difficultText = "0";
    [ObservableProperty] private string goalText = string.Empty;
    [ObservableProperty] private bool limitReached;
    [ObservableProperty] private bool canContinue;
    [ObservableProperty] private string continueText = string.Empty;

    public async Task RefreshAsync()
    {
        ScreenTitle = "Обучение";
        var data = await dashboard.GetAsync(CancellationToken.None);
        DueText = data.DueTodayCount.ToString();
        OverdueText = data.OverdueCount.ToString();
        NewText = data.NewCount.ToString();
        DifficultText = data.DifficultCount.ToString();
        GoalText = $"Сегодня {data.ReviewsToday} из {data.DailyReviewLimit}";
        LimitReached = data.LimitReached;
        CanContinue = session.HasSession;
        ContinueText = session.HasSession ? $"Продолжить сессию · {session.Remaining.Count}" : string.Empty;

        var user = await settings.GetAsync(CancellationToken.None);
        var (reviewsToday, newToday) = await reviews.TodayCountsAsync(CancellationToken.None);
        var allTerms = await terms.ListAsync(CancellationToken.None);
        var allDecks = await decks.ListAsync(CancellationToken.None);
        DeckRows.Clear();
        foreach (var deck in allDecks)
        {
            var due = ReviewQueuePlanner.Plan(allTerms, clock.UtcNow, clock.TimeZone, new QueueRequest(
                StudyMode.Deck, deck.Id, user.IncludeNewTerms, user.DailyReviewLimit, user.DailyNewTermsLimit,
                reviewsToday, newToday, user.DifficultEaseThreshold, true)).Count;
            DeckRows.Add(new DeckStudyRow
            {
                Id = deck.Id,
                Name = deck.Name,
                Detail = due == 0 ? deck.Description : $"К повторению: {due}"
            });
        }
    }

    [RelayCommand]
    private Task StartAllAsync() => navigator.StartReviewAsync(StudyMode.DueMix, null, false, false);

    [RelayCommand]
    private Task StartBeyondLimitAsync() => navigator.StartReviewAsync(StudyMode.DueMix, null, true, false);

    [RelayCommand]
    private Task StartDifficultAsync() => navigator.StartReviewAsync(StudyMode.Difficult, null, true, false);

    [RelayCommand]
    private Task StartNewAsync() => navigator.StartReviewAsync(StudyMode.NewOnly, null, false, false);

    [RelayCommand]
    private Task StartWrittenAsync() => navigator.StartWrittenRecallAsync();

    [RelayCommand]
    private Task StartTestAsync() => navigator.StartAssessmentAsync(AssessmentMode.Test);

    [RelayCommand]
    private Task StartExamAsync() => navigator.StartAssessmentAsync(AssessmentMode.Exam);

    [RelayCommand]
    private void StartLab() => navigator.OpenLab();

    [RelayCommand]
    private Task StartDeckAsync(Guid deckId) => navigator.StartReviewAsync(StudyMode.Deck, deckId, false, false);

    [RelayCommand]
    private Task ContinueAsync() => navigator.StartReviewAsync(session.Mode, session.DeckId, session.IgnoreLimit, true);
}
