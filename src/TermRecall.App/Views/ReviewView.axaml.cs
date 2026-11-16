using Avalonia.Controls;
using Avalonia.Input;
using TermRecall.ViewModels;

namespace TermRecall.Views;

public partial class ReviewView : UserControl
{
    public ReviewView()
    {
        InitializeComponent();
        KeyDown += OnKeyDown;
        Focusable = true;
        AttachedToVisualTree += (_, _) => Focus();
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not ReviewSessionViewModel session || !session.IsRevealed)
        {
            return;
        }

        var quality = e.Key switch
        {
            Key.D0 or Key.NumPad0 => "0",
            Key.D1 or Key.NumPad1 => "1",
            Key.D2 or Key.NumPad2 => "2",
            Key.D3 or Key.NumPad3 => "3",
            Key.D4 or Key.NumPad4 => "4",
            Key.D5 or Key.NumPad5 => "5",
            _ => null
        };
        if (quality is null)
        {
            return;
        }

        if (session.GradeCommand.CanExecute(quality))
        {
            session.GradeCommand.Execute(quality);
            e.Handled = true;
        }
    }
}
