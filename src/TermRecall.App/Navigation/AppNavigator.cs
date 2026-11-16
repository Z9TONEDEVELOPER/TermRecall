using Microsoft.Extensions.DependencyInjection;
using TermRecall.Domain.Enums;
using TermRecall.Services;
using TermRecall.ViewModels;

namespace TermRecall.Navigation;

public interface IAppNavigator
{
    void ShowTab(int index);
    Task ShowTabAsync(int index);
    void Back();
    void Notify(string message);
    Task<bool> ConfirmAsync(string title, string message, string confirmText, bool danger);
    Task OpenSettingsAsync();
    Task OpenTermAsync(Guid id);
    Task OpenTermEditorAsync(Guid? termId);
    Task OpenDeckEditorAsync(Guid? deckId);
    Task OpenHistoryAsync(Guid? termId);
    Task StartReviewAsync(StudyMode mode, Guid? deckId, bool ignoreLimit, bool resume);
    Task StartWrittenRecallAsync();
    Task StartAssessmentAsync(AssessmentMode mode);
    void OpenLab();
    Task OpenCardDraftAsync();
}

public sealed class AppNavigator(IServiceProvider services) : IAppNavigator
{
    public event Action<ViewModelBase>? PageOpened;
    public event Action? BackRequested;
    public event Action<int>? TabRequested;
    public event Action<string>? NotificationRequested;
    public Func<string, string, string, bool, Task<bool>>? ConfirmHandler { get; set; }

    public void ShowTab(int index) => TabRequested?.Invoke(index);
    public Task ShowTabAsync(int index)
    {
        ShowTab(index);
        return Task.CompletedTask;
    }
    public void Back() => BackRequested?.Invoke();
    public void Notify(string message) => NotificationRequested?.Invoke(message);

    public Task<bool> ConfirmAsync(string title, string message, string confirmText, bool danger)
        => ConfirmHandler?.Invoke(title, message, confirmText, danger) ?? Task.FromResult(false);

    public async Task OpenSettingsAsync()
    {
        var page = services.GetRequiredService<SettingsViewModel>();
        await page.LoadAsync();
        PageOpened?.Invoke(page);
    }

    public async Task OpenTermAsync(Guid id)
    {
        var page = services.GetRequiredService<TermDetailsViewModel>();
        await page.LoadAsync(id);
        PageOpened?.Invoke(page);
    }

    public async Task OpenTermEditorAsync(Guid? termId)
    {
        var page = services.GetRequiredService<TermEditViewModel>();
        await page.LoadAsync(termId);
        PageOpened?.Invoke(page);
    }

    public async Task OpenDeckEditorAsync(Guid? deckId)
    {
        var page = services.GetRequiredService<DeckEditViewModel>();
        await page.LoadAsync(deckId);
        PageOpened?.Invoke(page);
    }

    public async Task OpenHistoryAsync(Guid? termId)
    {
        var page = services.GetRequiredService<HistoryViewModel>();
        await page.LoadAsync(termId);
        PageOpened?.Invoke(page);
    }

    public async Task StartReviewAsync(StudyMode mode, Guid? deckId, bool ignoreLimit, bool resume)
    {
        var page = services.GetRequiredService<ReviewSessionViewModel>();
        await page.StartAsync(mode, deckId, ignoreLimit, resume);
        PageOpened?.Invoke(page);
    }

    public async Task StartWrittenRecallAsync()
    {
        var page = services.GetRequiredService<WrittenRecallViewModel>();
        await page.StartAsync();
        PageOpened?.Invoke(page);
    }

    public async Task StartAssessmentAsync(AssessmentMode mode)
    {
        var page = services.GetRequiredService<AssessmentViewModel>();
        await page.StartAsync(mode);
        PageOpened?.Invoke(page);
    }

    public void OpenLab()
    {
        var page = services.GetRequiredService<LabViewModel>();
        page.Open();
        PageOpened?.Invoke(page);
    }

    public async Task OpenCardDraftAsync()
    {
        var page = services.GetRequiredService<CardDraftViewModel>();
        await page.LoadAsync();
        PageOpened?.Invoke(page);
    }
}
