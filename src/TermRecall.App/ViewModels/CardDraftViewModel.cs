using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TermRecall.Application.Exceptions;
using TermRecall.Application.Services;
using TermRecall.Domain.Algorithms;
using TermRecall.Navigation;

namespace TermRecall.ViewModels;

public partial class CardDraftViewModel(ICardDraftService drafts, IDeckService decks, IAppNavigator navigator) : ViewModelBase
{
    public ObservableCollection<NamedOption> DeckOptions { get; } = [];

    [ObservableProperty] private string source = string.Empty;
    [ObservableProperty] private string preview = "Пока нет строк с разделителем.";
    [ObservableProperty] private NamedOption? selectedDeck;
    [ObservableProperty] private string error = string.Empty;

    public async Task LoadAsync()
    {
        ScreenTitle = "Карточки из текста";
        Error = string.Empty;
        DeckOptions.Clear();
        foreach (var deck in await decks.ListAsync(CancellationToken.None))
        {
            DeckOptions.Add(new NamedOption { Id = deck.Id, Label = deck.Name });
        }

        SelectedDeck = DeckOptions.FirstOrDefault();
        UpdatePreview();
    }

    partial void OnSourceChanged(string value) => UpdatePreview();

    [RelayCommand]
    private async Task CreateAsync()
    {
        if (SelectedDeck?.Id is not Guid deckId)
        {
            Error = "Сначала создайте набор.";
            return;
        }

        try
        {
            var result = await drafts.CreateAsync(deckId, Source, CancellationToken.None);
            navigator.Notify($"Добавлено {result.Added}, пропущено {result.Skipped}. Сроки повторения не менялись");
            navigator.Back();
        }
        catch (ValidationException exception)
        {
            Error = exception.Message;
        }
    }

    private void UpdatePreview()
    {
        var count = CardDrafts.Parse(Source).Count;
        Preview = count == 0
            ? "Каждая строка: термин, затем « - » или « — », затем определение. Строка без разделителя не станет карточкой."
            : $"Будет создано карточек: {count}. Это новые термины, интервал начнётся с нуля.";
    }
}
