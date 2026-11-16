using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TermRecall.Application.Services;
using TermRecall.Domain.Algorithms;
using TermRecall.Domain.Enums;
using TermRecall.Navigation;
using TermRecall.Services;

namespace TermRecall.ViewModels;

public sealed class QuizOption
{
    public required Guid TermId { get; init; }
    public required string Text { get; init; }
}

public partial class AssessmentViewModel(IAssessmentService assessments, IAppNavigator navigator) : ViewModelBase
{
    private readonly List<ChoiceQuestion> _questions = [];
    private readonly List<string> _missed = [];
    private readonly Stopwatch _watch = new();
    private AssessmentMode _mode = AssessmentMode.Test;
    private int _index = -1;
    private int _correct;

    public ObservableCollection<QuizOption> Options { get; } = [];

    [ObservableProperty] private bool hasQuestion;
    [ObservableProperty] private bool isComplete;
    [ObservableProperty] private bool showFeedback;
    [ObservableProperty] private bool canAnswer = true;
    [ObservableProperty] private string prompt = string.Empty;
    [ObservableProperty] private string progressText = string.Empty;
    [ObservableProperty] private double progress;
    [ObservableProperty] private string feedback = string.Empty;
    [ObservableProperty] private string summary = string.Empty;
    [ObservableProperty] private string modeNote = string.Empty;

    public async Task StartAsync(AssessmentMode mode)
    {
        _mode = mode;
        _questions.Clear();
        _missed.Clear();
        _index = -1;
        _correct = 0;
        IsComplete = false;
        ShowFeedback = false;
        ScreenTitle = mode == AssessmentMode.Exam ? "Экзамен" : "Тест";
        var built = await assessments.BuildAsync(mode, CancellationToken.None);
        _questions.AddRange(built);
        HasQuestion = _questions.Count > 0;
        ModeNote = mode == AssessmentMode.Exam
            ? $"{_questions.Count} вопросов. Зачёт — не меньше 70% верных. Дата повторения не меняется."
            : "Выберите определение. Верный ответ виден сразу. Дата повторения не меняется.";
        if (!HasQuestion)
        {
            IsComplete = true;
            Summary = "Для теста нужно хотя бы два термина с разными определениями.";
            return;
        }

        ShowNext();
    }

    [RelayCommand]
    private async Task ChooseAsync(QuizOption? option)
    {
        if (!CanAnswer || option is null || _index < 0 || _index >= _questions.Count)
        {
            return;
        }

        CanAnswer = false;
        var question = _questions[_index];
        var elapsed = (int)Math.Min(int.MaxValue, _watch.ElapsedMilliseconds);
        var correct = await assessments.RecordAsync(_mode, question.TermId, option.Text, elapsed, CancellationToken.None);
        if (correct)
        {
            _correct++;
        }
        else
        {
            var answer = question.Options.First(item => item.TermId == question.TermId).Text;
            _missed.Add($"{question.Prompt}: {answer}");
        }

        if (_mode == AssessmentMode.Test)
        {
            ShowFeedback = true;
            Feedback = correct
                ? "Верно."
                : "Неверно. Определение: " + question.Options.First(item => item.TermId == question.TermId).Text;
            return;
        }

        if (_index + 1 >= _questions.Count)
        {
            Finish();
            return;
        }

        ShowNext();
    }

    [RelayCommand]
    private void Continue()
    {
        if (_index + 1 >= _questions.Count)
        {
            Finish();
            return;
        }

        ShowNext();
    }

    [RelayCommand]
    private void FinishSession() => navigator.ShowTab(1);

    private void ShowNext()
    {
        _index++;
        ShowFeedback = false;
        CanAnswer = true;
        var question = _questions[_index];
        Prompt = question.Prompt;
        Options.Clear();
        foreach (var option in question.Options)
        {
            Options.Add(new QuizOption { TermId = option.TermId, Text = option.Text });
        }

        ProgressText = $"{_index + 1} из {_questions.Count}";
        Progress = _questions.Count == 0 ? 0 : (double)_index / _questions.Count;
        _watch.Restart();
    }

    private void Finish()
    {
        HasQuestion = false;
        ShowFeedback = false;
        CanAnswer = false;
        IsComplete = true;
        Progress = 1;
        var total = _questions.Count;
        var percent = total == 0 ? 0 : (int)Math.Round(100.0 * _correct / total);
        if (_mode == AssessmentMode.Exam)
        {
            var verdict = ChoiceQuiz.Passed(_correct, total) ? "Зачёт." : "Пока не зачёт.";
            Summary = $"{verdict} Верных ответов: {_correct} из {total} ({percent}%). Расписание повторений не изменилось.";
        }
        else
        {
            Summary = $"Тест завершён. Верных ответов: {_correct} из {total} ({percent}%). Расписание повторений не изменилось.";
        }

        if (_missed.Count > 0)
        {
            Summary += "\n" + string.Join("\n", _missed.Take(5));
        }
    }
}
