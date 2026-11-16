using Avalonia.Controls;
using Avalonia.Interactivity;

namespace TermRecall.Views;

public partial class MainView : UserControl
{
    public MainView()
    {
        InitializeComponent();
        AttachedToVisualTree += (_, _) =>
        {
            TopLevel.SetAutoSafeAreaPadding(this, true);
            if (TopLevel.GetTopLevel(this) is { } top)
            {
                top.BackRequested += OnBackRequested;
            }
        };
        DetachedFromVisualTree += (_, _) =>
        {
            if (TopLevel.GetTopLevel(this) is { } top)
            {
                top.BackRequested -= OnBackRequested;
            }
        };
    }

    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (DataContext is ViewModels.ShellViewModel shell && shell.CanGoBack)
        {
            shell.Pop();
            e.Handled = true;
        }
    }
}
