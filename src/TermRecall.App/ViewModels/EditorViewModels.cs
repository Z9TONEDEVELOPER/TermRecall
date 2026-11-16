using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TermRecall.Application.Abstractions;
using TermRecall.Application.DTOs;
using TermRecall.Application.Exceptions;
using TermRecall.Application.Services;
using TermRecall.Domain.Entities;
using TermRecall.Domain.Enums;
using TermRecall.Navigation;
using TermRecall.Services;

namespace TermRecall.ViewModels;

public sealed class NamedOption
{
    public required Guid? Id { get; init; }
    public required string Label { get; init; }
    public override string ToString() => Label;
}

public partial class TermEditViewModel(
    ITermService terms,
    IDeckService decks,
    ICategoryRepository categories,
    IAppNavigator navigator) : ViewModelBase
{
    public ObservableCollection<NamedOption> DeckOptions { get; } = [];
    public ObservableCollection<NamedOption> CategoryOptions { get; } = [];

    [ObservableProperty] private string titleText = string.Empty;
    [ObservableProperty] private string definition = string.Empty;
    [ObservableProperty] private string example = string.Empty;
    [ObservableProperty] private string explanation = string.Empty;
    [ObservableProperty] private string code = string.Empty;
    [ObservableProperty] private string link = string.Empty;
    [ObservableProperty] private string tags = string.Empty;
    [ObservableProperty] private bool archived;
    [ObservableProperty] private string newCategory = string.Empty;
    [ObservableProperty] private NamedOption? selectedDeck;
    [ObservableProperty] private NamedOption? selectedCategory;
    [ObservableProperty] private string error = string.Empty;
    private Guid? _id;

    public async Task LoadAsync(Guid? termId)
    {
        _id = termId;
        ScreenTitle = termId is null ? "Новый термин" : "Редактирование";
        Error = string.Empty;
        DeckOptions.Clear();
        foreach (var deck in await decks.ListAsync(CancellationToken.None))
        {
            DeckOptions.Add(new NamedOption { Id = deck.Id, Label = deck.Name });
        }

        CategoryOptions.Clear();
        CategoryOptions.Add(new NamedOption { Id = null, Label = "Без категории" });
        foreach (var category in await categories.ListAsync(CancellationToken.None))
        {
            CategoryOptions.Add(new NamedOption { Id = category.Id, Label = category.Name });
        }

        if (termId is null)
        {
            TitleText = string.Empty;
            Definition = string.Empty;
            Example = string.Empty;
            Explanation = string.Empty;
            Code = string.Empty;
            Link = string.Empty;
            Tags = string.Empty;
            Archived = false;
            NewCategory = string.Empty;
            SelectedDeck = DeckOptions.FirstOrDefault();
            SelectedCategory = CategoryOptions.FirstOrDefault();
            return;
        }

        var term = await terms.GetAsync(termId.Value, CancellationToken.None);
        TitleText = term.Title;
        Definition = term.Definition;
        Example = term.Example;
        Explanation = term.Explanation;
        Code = term.Code;
        Link = term.ReferenceUrl;
        Tags = string.Join(", ", term.Tags);
        Archived = term.Archived;
        SelectedDeck = DeckOptions.FirstOrDefault(option => option.Id == term.DeckId) ?? DeckOptions.FirstOrDefault();
        SelectedCategory = CategoryOptions.FirstOrDefault(option => option.Id == term.CategoryId) ?? CategoryOptions[0];
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (SelectedDeck?.Id is not Guid deckId)
        {
            Error = "Сначала создайте набор терминов.";
            return;
        }

        try
        {
            await terms.SaveAsync(new TermDraft(
                _id,
                TitleText,
                Definition,
                Example,
                Explanation,
                deckId,
                string.IsNullOrWhiteSpace(NewCategory) ? SelectedCategory?.Id : null,
                string.IsNullOrWhiteSpace(NewCategory) ? null : NewCategory,
                Code,
                Link,
                Tags,
                Archived), CancellationToken.None);
            navigator.Notify(_id is null ? "Термин добавлен" : "Термин сохранён");
            navigator.Back();
        }
        catch (Exception exception) when (exception is ValidationException or NotFoundException)
        {
            Error = exception.Message;
        }
    }
}

public partial class DeckEditViewModel(IDeckService decks, IAppNavigator navigator) : ViewModelBase
{
    [ObservableProperty] private string name = string.Empty;
    [ObservableProperty] private string description = string.Empty;
    [ObservableProperty] private string error = string.Empty;
    private Guid? _id;

    public async Task LoadAsync(Guid? deckId)
    {
        _id = deckId;
        ScreenTitle = deckId is null ? "Новый набор" : "Набор";
        Error = string.Empty;
        if (deckId is null)
        {
            Name = string.Empty;
            Description = string.Empty;
            return;
        }

        var deck = (await decks.ListAsync(CancellationToken.None)).First(item => item.Id == deckId);
        Name = deck.Name;
        Description = deck.Description;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            await decks.SaveAsync(_id, Name, Description, CancellationToken.None);
            navigator.Notify("Набор сохранён");
            navigator.Back();
        }
        catch (Exception exception) when (exception is ValidationException or NotFoundException)
        {
            Error = exception.Message;
        }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (_id is not Guid id)
        {
            navigator.Back();
            return;
        }

        var confirmed = await navigator.ConfirmAsync("Удалить набор?", "Термины этого набора и их история повторений будут удалены.", "Удалить", true);
        if (!confirmed)
        {
            return;
        }

        await decks.DeleteAsync(id, CancellationToken.None);
        navigator.Notify("Набор удалён");
        navigator.Back();
    }
}

public partial class TermDetailsViewModel(
    ITermService terms,
    IDeckService decks,
    ICategoryRepository categories,
    IFavoriteService favorites,
    ITermMediaStore media,
    IDocumentPicker picker,
    IAudioPlayback audio,
    IAppNavigator navigator,
    IClock clock) : ViewModelBase
{
    private Guid _id;

    [ObservableProperty] private string titleText = string.Empty;
    [ObservableProperty] private string definition = string.Empty;
    [ObservableProperty] private string example = string.Empty;
    [ObservableProperty] private string explanation = string.Empty;
    [ObservableProperty] private string meta = string.Empty;
    [ObservableProperty] private string schedule = string.Empty;
    [ObservableProperty] private bool hasExample;
    [ObservableProperty] private bool hasExplanation;
    [ObservableProperty] private string favoriteText = "В избранное";
    [ObservableProperty] private string notes = string.Empty;
    [ObservableProperty] private bool hasNotes;
    [ObservableProperty] private Bitmap? picture;
    [ObservableProperty] private bool hasPicture;
    [ObservableProperty] private bool hasAudio;
    [ObservableProperty] private string mediaNote = "Картинка png, jpg, webp или звук mp3, m4a, wav, aac. Не больше 1,5 МБ: так файл помещается в JSON и переносится на другое устройство.";
    private string? _audioPath;

    public async Task LoadAsync(Guid id)
    {
        _id = id;
        ScreenTitle = "Термин";
        var term = await terms.GetAsync(id, CancellationToken.None);
        var deck = (await decks.ListAsync(CancellationToken.None)).FirstOrDefault(item => item.Id == term.DeckId)?.Name ?? "Без набора";
        var category = term.CategoryId is Guid categoryId
            ? (await categories.GetAsync(categoryId, CancellationToken.None))?.Name ?? "Без категории"
            : "Без категории";
        TitleText = term.Title;
        Definition = term.Definition;
        Example = term.Example;
        Explanation = term.Explanation;
        HasExample = !string.IsNullOrWhiteSpace(term.Example);
        HasExplanation = !string.IsNullOrWhiteSpace(term.Explanation);
        Meta = term.Archived
            ? $"{deck} · {category} · {TextFormat.Status(term.Status)} · в архиве"
            : $"{deck} · {category} · {TextFormat.Status(term.Status)}";
        var lines = new List<string>();
        if (!string.IsNullOrWhiteSpace(term.Code))
        {
            lines.Add("Код: " + term.Code.Trim());
        }

        if (!string.IsNullOrWhiteSpace(term.ReferenceUrl))
        {
            lines.Add("Ссылка: " + term.ReferenceUrl.Trim());
        }

        if (term.Tags.Count > 0)
        {
            lines.Add("Теги: " + string.Join(", ", term.Tags));
        }

        Notes = string.Join("\n", lines);
        HasNotes = lines.Count > 0;
        await LoadMediaAsync();
        Schedule = $"Лёгкость {TextFormat.Decimal(term.EaseFactor)} · интервал {term.IntervalDays} дн. · успешных повторений {term.RepetitionCount} · срывов {term.LapseCount}\nСледующее повторение: {TextFormat.When(term.NextReviewAtUtc, clock.TimeZone)}\nПоследнее повторение: {TextFormat.When(term.LastReviewedAtUtc, clock.TimeZone)}";
        FavoriteText = await favorites.IsFavoriteAsync(id, CancellationToken.None) ? "Убрать из избранного" : "В избранное";
    }

    [RelayCommand]
    private async Task AttachAsync()
    {
        var file = await picker.OpenFileAsync(CancellationToken.None);
        if (file is null)
        {
            return;
        }

        try
        {
            await media.AddAsync(_id, file.Name, file.Bytes, CancellationToken.None);
            await LoadMediaAsync();
            navigator.Notify("Файл сохранён локально");
        }
        catch (ValidationException exception)
        {
            navigator.Notify(exception.Message);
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

    private async Task LoadMediaAsync()
    {
        Picture?.Dispose();
        Picture = null;
        HasPicture = false;
        HasAudio = false;
        _audioPath = null;
        foreach (var item in await media.ListAsync(_id, CancellationToken.None))
        {
            if (item.Kind == MediaKind.Image && File.Exists(item.AbsolutePath))
            {
                try
                {
                    await using var stream = File.OpenRead(item.AbsolutePath);
                    Picture = new Bitmap(stream);
                    HasPicture = true;
                }
                catch (Exception)
                {
                    HasPicture = false;
                }
            }

            if (item.Kind == MediaKind.Audio && File.Exists(item.AbsolutePath))
            {
                _audioPath = item.AbsolutePath;
                HasAudio = true;
            }
        }
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync()
    {
        var marked = await favorites.ToggleAsync(_id, CancellationToken.None);
        FavoriteText = marked ? "Убрать из избранного" : "В избранное";
        navigator.Notify(marked ? "Термин в избранном" : "Термин убран из избранного");
    }

    [RelayCommand]
    private Task EditAsync() => navigator.OpenTermEditorAsync(_id);

    [RelayCommand]
    private Task HistoryAsync() => navigator.OpenHistoryAsync(_id);

    [RelayCommand]
    private async Task DeleteAsync()
    {
        var confirmed = await navigator.ConfirmAsync("Удалить термин?", "История повторений этого термина тоже будет удалена.", "Удалить", true);
        if (!confirmed)
        {
            return;
        }

        await terms.DeleteAsync(_id, CancellationToken.None);
        navigator.Notify("Термин удалён");
        navigator.Back();
    }
}

public sealed class HistoryRow
{
    public required string Title { get; init; }
    public required string When { get; init; }
    public required string Change { get; init; }
    public required string Note { get; init; }
}

public partial class HistoryViewModel(
    IReviewService reviews,
    ITermService terms,
    IClock clock) : ViewModelBase
{
    public ObservableCollection<HistoryRow> Rows { get; } = [];
    [ObservableProperty] private bool isEmpty;

    public async Task LoadAsync(Guid? termId)
    {
        var records = await reviews.HistoryAsync(termId, CancellationToken.None);
        var allTerms = await terms.ListAsync(CancellationToken.None);
        ScreenTitle = termId is null ? "История" : "История термина";
        Rows.Clear();
        foreach (var record in records.OrderByDescending(item => item.ReviewedAtUtc))
        {
            var title = allTerms.FirstOrDefault(term => term.Id == record.TermId)?.Title ?? "Удалённый термин";
            var duration = record.ResponseDurationMs is int ms ? $" · {ms / 1000.0:0.#} с" : string.Empty;
            Rows.Add(new HistoryRow
            {
                Title = title,
                When = TextFormat.When(record.ReviewedAtUtc, clock.TimeZone) + duration,
                Change = $"q = {record.Quality} · I {record.PreviousInterval} → {record.NewInterval} · EF {TextFormat.Decimal(record.PreviousEaseFactor)} → {TextFormat.Decimal(record.NewEaseFactor)} · n {record.RepetitionCountBefore} → {record.RepetitionCountAfter}",
                Note = record.CalculationNote
            });
        }

        IsEmpty = Rows.Count == 0;
    }
}
