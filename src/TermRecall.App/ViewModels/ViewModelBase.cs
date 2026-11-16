using CommunityToolkit.Mvvm.ComponentModel;

namespace TermRecall.ViewModels;

public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty] private string screenTitle = "TermRecall";
}

public interface IRefreshable
{
    Task RefreshAsync();
}
