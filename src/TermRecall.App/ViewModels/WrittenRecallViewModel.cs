using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TermRecall.Application.Abstractions;
using TermRecall.Application.Exceptions;
using TermRecall.Application.Services;
using TermRecall.Application.Validation;
using TermRecall.Domain.Entities;
using TermRecall.Domain.Enums;
using TermRecall.Navigation;
using TermRecall.Services;

namespace TermRecall.ViewModels;

public partial class WrittenRecallViewModel(
    IReviewService reviews,
    IWrittenRecallService written,
    ICategoryRepository categories,
    IAppNavigator navigator) : ViewModelBase
{
    private readonly List<Term> _queue = [];
    private readonly List<int> _grades = [];
    private readonly Stopwatch _watch = new();
    private readonly Stopwatch _session = new();
    private int _index = -1;

    [ObservableProperty] private bool hasCards;
    [ObservableProperty] private bool isChecked;
    [ObservableProperty] private bool isComplete;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string cardTitle = string.Empty;
    [ObservableProperty] private string cardCategory = string.Empty;
    [ObservableProperty] private string answerText = string.Empty;
    [ObservableProperty] private string officialDefinition = string.Empty;
    [ObservableProperty] private string ownAnswer = string.Empty;
    [ObservableProperty] private string progressText = string.Empty;
    [ObservableProperty] private double progress;
    [ObservableProperty] private string summary = string.Empty;
    [ObservableProperty] private string resultReviewed = "0";
    [ObservableProperty] private string resultAverage = "0";
    [ObservableProperty] private string resultTime = "0 с";

    public bool ShowComposer => HasCards && !IsChecked;

    public bool ShowCompare => HasCards && IsChecked;

    partial void OnHasCardsChanged(bool value) => NotifyPanels();

    partial void OnIsCheckedChanged(bool value) => NotifyPanels();

    private void NotifyPanels()
    {
        OnPropertyChanged(nameof(ShowComposer));
        OnPropertyChanged(nameof(ShowCompare));
    }

    public async Task StartAsync()
    {
        ScreenTitle = "Вспомни определение";
        _queue.Clear();
        _grades.Clear();
        _index = -1;
        IsComplete = false;
        IsChecked = false;
        var built = await reviews.BuildQueueAsync(StudyMode.DueMix, null, false, CancellationToken.None);
        _queue.AddRange(built);
        HasCards = _queue.Count > 0;
        if (!HasCards)
        {
            IsComplete = true;
            Summary = "Сейчас нет карточек для письменной тренировки. Дата повторения при этом не меняется.";
            return;
        }

        _session.Restart();
        await ShowNextAsync();
    }

    [RelayCommand]
    private void Check()
    {
        if (!HasCards || IsChecked)
        {
            return;
        }

        try
        {
            InputRules.WrittenResponse(AnswerText);
        }
        catch (ValidationException exception)
        {
            navigator.Notify(exception.Message);
            return;
        }

        OwnAnswer = AnswerText.Trim();
        IsChecked = true;
        _watch.Stop();
    }

    [RelayCommand]
    private async Task GradeAsync(object? parameter)
    {
        if (IsBusy || !IsChecked || _index < 0 || _index >= _queue.Count || !int.TryParse(parameter?.ToString(), out var quality))
        {
            return;
        }

        IsBusy = true;
        try
        {
            var term = _queue[_index];
            await written.SaveAsync(term.Id, OwnAnswer, quality, (int)_watch.ElapsedMilliseconds, CancellationToken.None);
            _grades.Add(quality);
            await ShowNextAsync();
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
    private void Finish() => navigator.ShowTab(1);

    private async Task ShowNextAsync()
    {
        _index++;
        if (_index >= _queue.Count)
        {
            HasCards = false;
            IsChecked = false;
            IsComplete = true;
            ResultReviewed = _grades.Count.ToString();
            ResultAverage = TextFormat.Decimal(_grades.Count == 0 ? 0 : _grades.Average());
            ResultTime = TextFormat.Duration(_session.Elapsed);
            Summary = "Письменная тренировка завершена. Дата повторения не изменилась.";
            return;
        }

        var term = _queue[_index];
        var category = "Без категории";
        if (term.CategoryId is Guid categoryId)
        {
            category = (await categories.GetAsync(categoryId, CancellationToken.None))?.Name ?? category;
        }

        CardTitle = term.Title;
        CardCategory = category;
        OfficialDefinition = term.Definition;
        AnswerText = string.Empty;
        OwnAnswer = string.Empty;
        IsChecked = false;
        Progress = (_index + 1d) / _queue.Count;
        ProgressText = $"{_index + 1} из {_queue.Count}";
        _watch.Restart();
    }
}
