using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using TermRecall.Navigation;

namespace TermRecall.ViewModels;

public partial class ShellViewModel : ViewModelBase
{
    private readonly IServiceProvider _services;
    private readonly AppNavigator _navigator;
    private readonly Stack<ViewModelBase> _stack = new();
    private TaskCompletionSource<bool>? _dialog;
    private CancellationTokenSource? _toast;

    public ShellViewModel(IServiceProvider services, AppNavigator navigator)
    {
        _services = services;
        _navigator = navigator;
        navigator.PageOpened += page => Push(page);
        navigator.BackRequested += () => Pop();
        navigator.TabRequested += ShowTab;
        navigator.NotificationRequested += message => _ = ShowToastAsync(message);
        navigator.ConfirmHandler = OpenDialogAsync;
        ShowTab(0);
    }

    [ObservableProperty] private ViewModelBase? currentPage;
    [ObservableProperty] private int selectedTab;
    [ObservableProperty] private bool showTabs = true;
    [ObservableProperty] private bool canGoBack;
    [ObservableProperty] private bool isDialogOpen;
    [ObservableProperty] private string dialogTitle = string.Empty;
    [ObservableProperty] private string dialogMessage = string.Empty;
    [ObservableProperty] private string dialogConfirm = "Подтвердить";
    [ObservableProperty] private bool dialogIsDanger;
    [ObservableProperty] private bool isToastOpen;
    [ObservableProperty] private string toastMessage = string.Empty;

    public bool IsHomeSelected => SelectedTab == 0;
    public bool IsStudySelected => SelectedTab == 1;
    public bool IsLibrarySelected => SelectedTab == 2;
    public bool IsStatsSelected => SelectedTab == 3;

    partial void OnSelectedTabChanged(int value)
    {
        OnPropertyChanged(nameof(IsHomeSelected));
        OnPropertyChanged(nameof(IsStudySelected));
        OnPropertyChanged(nameof(IsLibrarySelected));
        OnPropertyChanged(nameof(IsStatsSelected));
    }

    public void ShowTab(int index)
    {
        SelectedTab = index;
        _stack.Clear();
        var page = index switch
        {
            1 => (ViewModelBase)_services.GetRequiredService<StudyViewModel>(),
            2 => _services.GetRequiredService<LibraryViewModel>(),
            3 => _services.GetRequiredService<StatisticsViewModel>(),
            _ => _services.GetRequiredService<DashboardViewModel>()
        };
        Present(page, root: true);
    }

    private void Push(ViewModelBase page)
    {
        if (CurrentPage is not null)
        {
            _stack.Push(CurrentPage);
        }

        Present(page, root: false);
    }

    [RelayCommand]
    private void GoBack() => Pop();

    public void Pop()
    {
        if (_stack.Count == 0)
        {
            return;
        }

        Present(_stack.Pop(), root: false);
    }

    [RelayCommand]
    private void SelectTab(string? index)
    {
        if (int.TryParse(index, out var tab))
        {
            ShowTab(tab);
        }
    }

    [RelayCommand]
    private void AcceptDialog() => CloseDialog(true);

    [RelayCommand]
    private void CancelDialog() => CloseDialog(false);

    private void Present(ViewModelBase page, bool root)
    {
        if (root)
        {
            _stack.Clear();
        }

        CurrentPage = page;
        ScreenTitle = page.ScreenTitle;
        ShowTabs = _stack.Count == 0;
        CanGoBack = _stack.Count > 0;
        if (page is IRefreshable refreshable)
        {
            _ = RefreshSafeAsync(refreshable);
        }
    }

    private async Task RefreshSafeAsync(IRefreshable refreshable)
    {
        try
        {
            await refreshable.RefreshAsync();
            if (CurrentPage is ViewModelBase page)
            {
                ScreenTitle = page.ScreenTitle;
            }
        }
        catch (Exception exception)
        {
            await ShowToastAsync(exception.Message);
        }
    }

    private Task<bool> OpenDialogAsync(string title, string message, string confirmText, bool danger)
    {
        DialogTitle = title;
        DialogMessage = message;
        DialogConfirm = confirmText;
        DialogIsDanger = danger;
        IsDialogOpen = true;
        _dialog = new TaskCompletionSource<bool>();
        return _dialog.Task;
    }

    private void CloseDialog(bool accepted)
    {
        IsDialogOpen = false;
        _dialog?.TrySetResult(accepted);
        _dialog = null;
    }

    private async Task ShowToastAsync(string message)
    {
        _toast?.Cancel();
        _toast = new CancellationTokenSource();
        var token = _toast.Token;
        ToastMessage = message;
        IsToastOpen = true;
        try
        {
            await Task.Delay(2600, token);
            IsToastOpen = false;
        }
        catch (OperationCanceledException)
        {
        }
    }
}
