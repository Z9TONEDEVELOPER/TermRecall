using Avalonia;
using Avalonia.Controls;

namespace TermRecall.Controls;

public partial class EmptyState : UserControl
{
    public static readonly StyledProperty<string> HeadlineProperty =
        AvaloniaProperty.Register<EmptyState, string>(nameof(Headline), "Пока пусто");

    public static readonly StyledProperty<string> MessageProperty =
        AvaloniaProperty.Register<EmptyState, string>(nameof(Message), string.Empty);

    public EmptyState() => InitializeComponent();

    public string Headline
    {
        get => GetValue(HeadlineProperty);
        set => SetValue(HeadlineProperty, value);
    }

    public string Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }
}
