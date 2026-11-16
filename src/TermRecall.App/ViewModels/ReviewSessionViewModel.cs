using System.Diagnostics;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TermRecall.Application.Abstractions;
using TermRecall.Application.Exceptions;
using TermRecall.Application.Services;
using TermRecall.Domain.Entities;
using TermRecall.Domain.Enums;
using TermRecall.Navigation;
using TermRecall.Services;

namespace TermRecall.ViewModels;

public partial class ReviewSessionViewModel(
    IReviewService reviews,
    ITermService terms,
    ICategoryRepository categories,
    ITermMediaStore media,
    IAudioPlayback audio,
    StudySessionState session,
    IAppNavigator navigator,
    IClock clock) : ViewModelBase
{
    private readonly List<Term> _queue = [];
    private readonly Stopwatch _watch = new();
    private int _index;

    [ObservableProperty] private bool hasCards;
    [ObservableProperty] private bool isComplete;
    [ObservableProperty] private bool isRevealed;
    [ObservableProperty] private string termKey = string.Empty;
    [ObservableProperty] private string cardTitle = string.Empty;
    [ObservableProperty] private string cardCategory = string.Empty;
    [ObservableProperty] private string cardDefinition = string.Empty;
    [ObservableProperty] private string cardExample = string.Empty;
    [ObservableProperty] private string cardExplanation = string.Empty;
    [ObservableProperty] private bool hasExample;
    [ObservableProperty] private bool hasExplanation;
    [ObservableProperty] private Bitmap? cardImage;
    [ObservableProperty] private bool hasImage;
    [ObservableProperty] private bool hasAudio;
    private string? _audioPath;
    [ObservableProperty] private string progressText = string.Empty;
    [ObservableProperty] private double progress;
    [ObservableProperty] private string calculation = string.Empty;
    [ObservableProperty] private string summary = string.Empty;
    [ObservableProperty] private string sessionLabel = string.Empty;
    [ObservableProperty] private bool showExtras = true;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool showResults;
    [ObservableProperty] private bool showEmpty;
    [ObservableProperty] private bool showRepeat;
    [ObservableProperty] private string resultReviewed = "0";
    [ObservableProperty] private string resultSuccessful = "0";
    [ObservableProperty] private string resultFailed = "0";
    [ObservableProperty] private string resultAverage = "0";
    [ObservableProperty] private string resultTime = "0 с";
    [ObservableProperty] private string resultIntervals = string.Empty;
    [ObservableProperty] private string resultMastered = "0";

    public bool ShowReveal => HasCards && !IsRevealed;

    public bool ShowGrades => HasCards && IsRevealed;

    public bool ShowCardImage => ShowGrades && HasImage;

    public bool ShowCardAudio => ShowGrades && HasAudio;

    partial void OnHasCardsChanged(bool value) => NotifyGradeVisibility();

    partial void OnIsRevealedChanged(bool value) => NotifyGradeVisibility();

    private void NotifyGradeVisibility()
    {
        OnPropertyChanged(nameof(ShowReveal));
        OnPropertyChanged(nameof(ShowGrades));
        OnPropertyChanged(nameof(ShowCardImage));
        OnPropertyChanged(nameof(ShowCardAudio));
    }

    partial void OnHasImageChanged(bool value) => NotifyGradeVisibility();

    partial void OnHasAudioChanged(bool value) => NotifyGradeVisibility();

    public async Task StartAsync(StudyMode mode, Guid? deckId, bool ignoreLimit, bool resume)
    {
        ScreenTitle = "Повторение";
        IsComplete = false;
        ShowResults = false;
        ShowEmpty = false;
        ShowRepeat = false;
        Calculation = string.Empty;
        _queue.Clear();
        if (resume && session.HasSession)
        {
            var all = await terms.ListAsync(CancellationToken.None);
            foreach (var id in session.Remaining.ToList())
            {
                var term = all.FirstOrDefault(item => item.Id == id);
                if (term is not null)
                {
                    _queue.Add(term);
                }
            }
        }
        else
        {
            session.Clear();
            session.Mode = mode;
            session.DeckId = deckId;
            session.IgnoreLimit = ignoreLimit;
            var built = await reviews.BuildQueueAsync(mode, deckId, ignoreLimit, CancellationToken.None);
            _queue.AddRange(built);
            session.Remaining.AddRange(_queue.Select(term => term.Id));
        }

        if (session.StartedAtUtc == default)
        {
            session.StartedAtUtc = clock.UtcNow;
        }

        BeginQueue(DescribeQueue(), ignoreLimit
            ? "Карточек для этого режима сейчас нет."
            : "На сегодня карточек больше нет. Можно выйти за дневной лимит на экране обучения.");
    }

    [RelayCommand]
    private async Task RepeatMistakesAsync()
    {
        if (session.Failed.Count == 0)
        {
            return;
        }

        var ids = session.Failed.ToList();
        var all = await terms.ListAsync(CancellationToken.None);
        _queue.Clear();
        foreach (var id in ids)
        {
            var term = all.FirstOrDefault(item => item.Id == id);
            if (term is not null)
            {
                _queue.Add(term);
            }
        }

        session.Clear();
        session.StartedAtUtc = clock.UtcNow;
        session.Remaining.AddRange(_queue.Select(term => term.Id));
        BeginQueue("Повтор ошибок этой сессии. Новая оценка снова сдвинет дату повторения.", "Этих терминов уже нет в библиотеке.");
    }

    private void BeginQueue(string label, string emptyMessage)
    {
        _index = 0;
        SessionLabel = label;
        HasCards = _queue.Count > 0;
        IsComplete = !HasCards;
        ShowResults = false;
        ShowEmpty = !HasCards;
        if (!HasCards)
        {
            Summary = emptyMessage;
            return;
        }

        _ = ShowCurrentAsync();
    }

    [RelayCommand]
    private void Reveal() => IsRevealed = true;

    [RelayCommand]
    private async Task GradeAsync(object? parameter)
    {
        if (IsBusy || !HasCards || _index >= _queue.Count || !int.TryParse(parameter?.ToString(), out var quality))
        {
            return;
        }

        IsBusy = true;
        try
        {
            var term = _queue[_index];
            var duration = (int)_watch.ElapsedMilliseconds;
            var outcome = await reviews.SubmitAsync(term.Id, quality, duration, CancellationToken.None);
            session.Reviewed++;
            session.Qualities.Add(quality);
            if (quality >= 3)
            {
                session.Successful++;
            }
            else
            {
                session.Failed.Add(term.Id);
            }

            if (outcome.Status == TermStatus.Mastered)
            {
                session.Mastered++;
            }

            if (outcome.PreviousInterval != outcome.NewInterval)
            {
                session.IntervalChanges++;
            }

            session.Remaining.Remove(term.Id);
            Calculation = $"Оценка {quality} из 5. Интервал {outcome.PreviousInterval} → {outcome.NewInterval} дн., лёгкость {TextFormat.Decimal(outcome.PreviousEaseFactor)} → {TextFormat.Decimal(outcome.NewEaseFactor)}. Следующее повторение: {TextFormat.When(outcome.NextReviewUtc, clock.TimeZone)}.";
            _index++;
            if (_index >= _queue.Count)
            {
                FinishSession();
                return;
            }

            await ShowCurrentAsync();
        }
        catch (Exception exception) when (exception is ValidationException or NotFoundException)
        {
            navigator.Notify(exception.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void PlayAudio()
    {
        if (string.IsNullOrWhiteSpace(_audioPath))
        {
            return;
        }

        try
        {
            audio.Play(_audioPath);
        }
        catch (Exception exception)
        {
            navigator.Notify("Не удалось воспроизвести звук. " + exception.Message);
        }
    }

    [RelayCommand]
    private void ToggleExtras() => ShowExtras = !ShowExtras;

    [RelayCommand]
    private void Pause() => navigator.Back();

    [RelayCommand]
    private void Finish() => navigator.ShowTab(0);

    private async Task ShowCurrentAsync()
    {
        var term = _queue[_index];
        var category = "Без категории";
        if (term.CategoryId is Guid categoryId)
        {
            category = (await categories.GetAsync(categoryId, CancellationToken.None))?.Name ?? category;
        }

        TermKey = term.Id.ToString("N") + ":" + _index;
        CardTitle = term.Title;
        CardCategory = category;
        CardDefinition = term.Definition;
        CardExample = term.Example;
        CardExplanation = term.Explanation;
        HasExample = !string.IsNullOrWhiteSpace(term.Example);
        HasExplanation = !string.IsNullOrWhiteSpace(term.Explanation);
        await LoadMediaAsync(term.Id);
        IsRevealed = false;
        Progress = (_index + 1d) / _queue.Count;
        ProgressText = $"{_index + 1} из {_queue.Count}";
        _watch.Restart();
    }

    private async Task LoadMediaAsync(Guid termId)
    {
        CardImage?.Dispose();
        CardImage = null;
        HasImage = false;
        HasAudio = false;
        _audioPath = null;
        foreach (var item in await media.ListAsync(termId, CancellationToken.None))
        {
            if (item.Kind == MediaKind.Image && File.Exists(item.AbsolutePath))
            {
                try
                {
                    await using var stream = File.OpenRead(item.AbsolutePath);
                    CardImage = new Bitmap(stream);
                    HasImage = true;
                }
                catch (Exception)
                {
                    HasImage = false;
                }
            }

            if (item.Kind == MediaKind.Audio)
            {
                _audioPath = item.AbsolutePath;
                HasAudio = File.Exists(item.AbsolutePath);
            }
        }
    }

    private string DescribeQueue()
    {
        var fresh = _queue.Count(term => term.Status == TermStatus.New && term.LastReviewedAtUtc is null);
        var scheduled = _queue.Count - fresh;
        if (_queue.Count == 0)
        {
            return string.Empty;
        }

        if (fresh == _queue.Count)
        {
            return "Сессия из новых терминов. Повторять уже изученные карточки сейчас не требуется.";
        }

        if (fresh == 0)
        {
            return "Повторение по сроку. Новых терминов в этой сессии нет.";
        }

        return $"По сроку: {scheduled}. Новые термины: {fresh}. Это разные части очереди.";
    }

    private void FinishSession()
    {
        var reviewed = session.Qualities.Count;
        var successful = session.Qualities.Count(quality => quality >= 3);
        var failedIds = session.Failed.ToList();
        var average = reviewed == 0 ? 0 : session.Qualities.Average();
        var intervalChanges = session.IntervalChanges;
        var mastered = session.Mastered;
        var elapsed = session.StartedAtUtc == default ? TimeSpan.Zero : clock.UtcNow - session.StartedAtUtc;
        session.Clear();
        session.Failed.AddRange(failedIds);
        HasCards = false;
        IsRevealed = false;
        IsComplete = true;
        ShowEmpty = false;
        ShowResults = reviewed > 0;
        ShowRepeat = failedIds.Count > 0;
        ResultReviewed = reviewed.ToString();
        ResultSuccessful = successful.ToString();
        ResultFailed = failedIds.Count.ToString();
        ResultAverage = TextFormat.Decimal(average);
        ResultTime = TextFormat.Duration(elapsed);
        ResultIntervals = intervalChanges == 0
            ? "Интервалы не изменились"
            : $"Интервал изменился у {intervalChanges}";
        ResultMastered = mastered.ToString();
        Summary = "Сессия завершена.";
    }
}
