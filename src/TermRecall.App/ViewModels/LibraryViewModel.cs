using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TermRecall.Application.Abstractions;
using TermRecall.Application.Services;
using TermRecall.Domain.Entities;
using TermRecall.Domain.Enums;
using TermRecall.Navigation;
using TermRecall.Services;

namespace TermRecall.ViewModels;

public partial class TermRow : ObservableObject
{
    public required Guid Id { get; init; }
    public required string Title { get; init; }
    public required string Definition { get; init; }
    public required string Meta { get; init; }
    public required string Status { get; init; }
    public required string FavoriteMark { get; init; }
    [ObservableProperty] private bool selected;
}

public sealed class FilterChip
{
    public required string Key { get; init; }
    public required string Label { get; init; }
    public bool Selected { get; set; }
}

public partial class LibraryViewModel(
    ITermService terms,
    IDeckService decks,
    ICategoryRepository categories,
    ISettingsService settings,
    IFavoriteService favorites,
    IClock clock,
    IAppNavigator navigator) : ViewModelBase, IRefreshable
{
    private List<Term> _terms = [];
    private HashSet<Guid> _favorites = [];
    private List<Deck> _decks = [];
    private List<Category> _categories = [];
    private double _difficultEase = 1.6;

    public ObservableCollection<TermRow> Rows { get; } = [];
    public ObservableCollection<FilterChip> DeckChips { get; } = [];
    public ObservableCollection<FilterChip> StatusChips { get; } = [];
    public ObservableCollection<FilterChip> CategoryChips { get; } = [];
    public ObservableCollection<NamedOption> MoveDecks { get; } = [];
    public IReadOnlyList<string> SortOptions { get; } = ["По названию", "По дате создания", "По следующему повторению", "По лёгкости", "По статусу"];

    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private string selectedSort = "По названию";
    [ObservableProperty] private bool isEmpty;
    [ObservableProperty] private string emptyText = "В библиотеке пока нет терминов.";
    [ObservableProperty] private bool selectionMode;
    [ObservableProperty] private NamedOption? moveDeck;

    public async Task RefreshAsync()
    {
        ScreenTitle = "Библиотека";
        _terms = (await terms.ListAsync(CancellationToken.None)).ToList();
        _favorites = (await favorites.ListIdsAsync(CancellationToken.None)).ToHashSet();
        _decks = (await decks.ListAsync(CancellationToken.None)).ToList();
        _categories = (await categories.ListAsync(CancellationToken.None)).ToList();
        _difficultEase = (await settings.GetAsync(CancellationToken.None)).DifficultEaseThreshold;
        var selectedDeck = DeckChips.FirstOrDefault(chip => chip.Selected)?.Key;
        var selectedStatus = StatusChips.FirstOrDefault(chip => chip.Selected)?.Key ?? "all";
        var selectedCategory = CategoryChips.FirstOrDefault(chip => chip.Selected)?.Key;
        DeckChips.Clear();
        DeckChips.Add(new FilterChip { Key = "all", Label = "Все наборы", Selected = selectedDeck is null || selectedDeck == "all" });
        foreach (var deck in _decks)
        {
            DeckChips.Add(new FilterChip { Key = deck.Id.ToString(), Label = deck.Name, Selected = selectedDeck == deck.Id.ToString() });
        }

        if (DeckChips.All(chip => !chip.Selected))
        {
            DeckChips[0].Selected = true;
        }

        StatusChips.Clear();
        foreach (var chip in new[]
                 {
                     new FilterChip { Key = "all", Label = "Все" },
                     new FilterChip { Key = "new", Label = "Новые" },
                     new FilterChip { Key = "learning", Label = "Изучаются" },
                     new FilterChip { Key = "mastered", Label = "Освоенные" },
                     new FilterChip { Key = "difficult", Label = "Сложные" },
                     new FilterChip { Key = "lowease", Label = "Низкая лёгкость" },
                     new FilterChip { Key = "favorite", Label = "Избранное" },
                     new FilterChip { Key = "archived", Label = "Архив" }
                 })
        {
            chip.Selected = chip.Key == selectedStatus;
            StatusChips.Add(chip);
        }

        CategoryChips.Clear();
        CategoryChips.Add(new FilterChip { Key = "all", Label = "Все категории", Selected = selectedCategory is null || selectedCategory == "all" });
        foreach (var category in _categories.OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            CategoryChips.Add(new FilterChip
            {
                Key = category.Id.ToString(),
                Label = category.Name,
                Selected = selectedCategory == category.Id.ToString()
            });
        }

        if (CategoryChips.All(chip => !chip.Selected))
        {
            CategoryChips[0].Selected = true;
        }

        var selectedMove = MoveDeck?.Id;
        MoveDecks.Clear();
        foreach (var deck in _decks)
        {
            MoveDecks.Add(new NamedOption { Id = deck.Id, Label = deck.Name });
        }

        MoveDeck = MoveDecks.FirstOrDefault(option => option.Id == selectedMove) ?? MoveDecks.FirstOrDefault();
        Apply();
    }

    partial void OnSearchTextChanged(string value) => Apply();
    partial void OnSelectedSortChanged(string value) => Apply();

    [RelayCommand]
    private void SelectDeck(string? key) => Select(DeckChips, key);

    [RelayCommand]
    private void SelectStatus(string? key) => Select(StatusChips, key);

    [RelayCommand]
    private void SelectCategory(string? key) => Select(CategoryChips, key);

    [RelayCommand]
    private void ToggleSelection() => SelectionMode = !SelectionMode;

    [RelayCommand]
    private async Task MoveSelectedAsync()
    {
        if (MoveDeck?.Id is not Guid deckId)
        {
            navigator.Notify("Сначала создайте набор");
            return;
        }

        var ids = SelectedIds();
        if (ids.Count == 0)
        {
            navigator.Notify("Сначала отметьте термины");
            return;
        }

        await terms.MoveAsync(ids, deckId, CancellationToken.None);
        navigator.Notify("Термины перенесены. Сроки повторения не изменились");
        await RefreshAsync();
    }

    [RelayCommand]
    private async Task ArchiveSelectedAsync() => await ChangeArchiveAsync(true, "Термины в архиве и не попадут в повторение");

    [RelayCommand]
    private async Task RestoreSelectedAsync() => await ChangeArchiveAsync(false, "Термины возвращены из архива");

    private async Task ChangeArchiveAsync(bool archived, string message)
    {
        var ids = SelectedIds();
        if (ids.Count == 0)
        {
            navigator.Notify("Сначала отметьте термины");
            return;
        }

        await terms.SetArchivedAsync(ids, archived, CancellationToken.None);
        navigator.Notify(message);
        await RefreshAsync();
    }

    private List<Guid> SelectedIds() => Rows.Where(row => row.Selected).Select(row => row.Id).ToList();

    [RelayCommand]
    private Task AddTermAsync() => navigator.OpenTermEditorAsync(null);

    [RelayCommand]
    private Task DraftCardsAsync() => navigator.OpenCardDraftAsync();

    [RelayCommand]
    private Task AddDeckAsync() => navigator.OpenDeckEditorAsync(null);

    [RelayCommand]
    private Task OpenTermAsync(Guid id) => navigator.OpenTermAsync(id);

    [RelayCommand]
    private async Task ToggleFavoriteAsync(Guid id)
    {
        var marked = await favorites.ToggleAsync(id, CancellationToken.None);
        if (marked)
        {
            _favorites.Add(id);
        }
        else
        {
            _favorites.Remove(id);
        }

        Apply();
    }

    private void Select(ObservableCollection<FilterChip> chips, string? key)
    {
        if (key is null)
        {
            return;
        }

        foreach (var chip in chips)
        {
            chip.Selected = chip.Key == key;
        }

        var snapshot = chips.ToList();
        chips.Clear();
        foreach (var chip in snapshot)
        {
            chips.Add(chip);
        }

        Apply();
    }

    private void Apply()
    {
        var query = SearchText.Trim();
        var deckKey = DeckChips.FirstOrDefault(chip => chip.Selected)?.Key ?? "all";
        var statusKey = StatusChips.FirstOrDefault(chip => chip.Selected)?.Key ?? "all";
        var categoryKey = CategoryChips.FirstOrDefault(chip => chip.Selected)?.Key ?? "all";
        IEnumerable<Term> filtered = _terms;
        if (deckKey != "all" && Guid.TryParse(deckKey, out var deckId))
        {
            filtered = filtered.Where(term => term.DeckId == deckId);
        }

        if (categoryKey != "all" && Guid.TryParse(categoryKey, out var categoryId))
        {
            filtered = filtered.Where(term => term.CategoryId == categoryId);
        }

        if (statusKey == "archived")
        {
            filtered = filtered.Where(term => term.Archived);
        }
        else
        {
            filtered = filtered.Where(term => !term.Archived);
            filtered = statusKey switch
            {
                "new" => filtered.Where(term => term.Status == TermStatus.New),
                "learning" => filtered.Where(term => term.Status is TermStatus.Learning or TermStatus.Review),
                "mastered" => filtered.Where(term => term.Status == TermStatus.Mastered),
                "difficult" => filtered.Where(term => term.Status == TermStatus.Difficult),
                "lowease" => filtered.Where(term => term.EaseFactor <= _difficultEase),
                "favorite" => filtered.Where(term => _favorites.Contains(term.Id)),
                _ => filtered
            };
        }

        if (query.Length > 0)
        {
            filtered = filtered.Where(term =>
                term.Title.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                || term.Definition.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                || term.Example.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                || term.Code.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                || term.ReferenceUrl.Contains(query, StringComparison.CurrentCultureIgnoreCase)
                || term.Tags.Any(tag => tag.Contains(query, StringComparison.CurrentCultureIgnoreCase)));
        }

        filtered = SelectedSort switch
        {
            "По дате создания" => filtered.OrderByDescending(term => term.CreatedAtUtc),
            "По следующему повторению" => filtered.OrderBy(term => term.NextReviewAtUtc ?? DateTime.MaxValue),
            "По лёгкости" => filtered.OrderBy(term => term.EaseFactor),
            "По статусу" => filtered.OrderBy(term => term.Status).ThenBy(term => term.Title, StringComparer.CurrentCultureIgnoreCase),
            _ => filtered.OrderBy(term => term.Title, StringComparer.CurrentCultureIgnoreCase)
        };

        Rows.Clear();
        foreach (var term in filtered)
        {
            var deck = _decks.FirstOrDefault(item => item.Id == term.DeckId)?.Name ?? "Без набора";
            var category = _categories.FirstOrDefault(item => item.Id == term.CategoryId)?.Name;
            var tags = term.Tags.Count == 0 ? string.Empty : " · " + string.Join(", ", term.Tags);
            Rows.Add(new TermRow
            {
                Id = term.Id,
                Title = term.Title,
                Definition = term.Definition,
                Status = TextFormat.Status(term.Status),
                FavoriteMark = _favorites.Contains(term.Id) ? "★" : "☆",
                Meta = (category is null
                    ? $"{deck} · лёгкость {TextFormat.Decimal(term.EaseFactor)} · {TextFormat.When(term.NextReviewAtUtc, clock.TimeZone)}"
                    : $"{deck} · {category} · лёгкость {TextFormat.Decimal(term.EaseFactor)}") + tags
            });
        }

        IsEmpty = Rows.Count == 0;
        EmptyText = _terms.Count == 0 ? "В библиотеке пока нет терминов." : "Ничего не найдено. Измените поиск или фильтр.";
    }
}
