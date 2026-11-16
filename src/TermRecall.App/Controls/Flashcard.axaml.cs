using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;

namespace TermRecall.Controls;

public partial class Flashcard : UserControl
{
    public static readonly StyledProperty<string> TermKeyProperty =
        AvaloniaProperty.Register<Flashcard, string>(nameof(TermKey), string.Empty);

    public static readonly StyledProperty<string> CardTitleProperty =
        AvaloniaProperty.Register<Flashcard, string>(nameof(CardTitle), string.Empty);

    public static readonly StyledProperty<string> CardCategoryProperty =
        AvaloniaProperty.Register<Flashcard, string>(nameof(CardCategory), string.Empty);

    public static readonly StyledProperty<string> CardDefinitionProperty =
        AvaloniaProperty.Register<Flashcard, string>(nameof(CardDefinition), string.Empty);

    public static readonly StyledProperty<string> CardExampleProperty =
        AvaloniaProperty.Register<Flashcard, string>(nameof(CardExample), string.Empty);

    public static readonly StyledProperty<string> CardExplanationProperty =
        AvaloniaProperty.Register<Flashcard, string>(nameof(CardExplanation), string.Empty);

    public static readonly StyledProperty<bool> ShowExampleProperty =
        AvaloniaProperty.Register<Flashcard, bool>(nameof(ShowExample));

    public static readonly StyledProperty<bool> ShowExplanationProperty =
        AvaloniaProperty.Register<Flashcard, bool>(nameof(ShowExplanation));

    public static readonly StyledProperty<bool> IsRevealedProperty =
        AvaloniaProperty.Register<Flashcard, bool>(nameof(IsRevealed));

    public static readonly StyledProperty<bool> ShowExtrasProperty =
        AvaloniaProperty.Register<Flashcard, bool>(nameof(ShowExtras), true);

    private readonly ScaleTransform _scale = new(1, 1);
    private bool _showBack;
    private int _version;

    public Flashcard()
    {
        InitializeComponent();
        RenderTransform = _scale;
        RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative);
    }

    public string TermKey
    {
        get => GetValue(TermKeyProperty);
        set => SetValue(TermKeyProperty, value);
    }

    public string CardTitle
    {
        get => GetValue(CardTitleProperty);
        set => SetValue(CardTitleProperty, value);
    }

    public string CardCategory
    {
        get => GetValue(CardCategoryProperty);
        set => SetValue(CardCategoryProperty, value);
    }

    public string CardDefinition
    {
        get => GetValue(CardDefinitionProperty);
        set => SetValue(CardDefinitionProperty, value);
    }

    public string CardExample
    {
        get => GetValue(CardExampleProperty);
        set => SetValue(CardExampleProperty, value);
    }

    public string CardExplanation
    {
        get => GetValue(CardExplanationProperty);
        set => SetValue(CardExplanationProperty, value);
    }

    public bool ShowExample
    {
        get => GetValue(ShowExampleProperty);
        set => SetValue(ShowExampleProperty, value);
    }

    public bool ShowExplanation
    {
        get => GetValue(ShowExplanationProperty);
        set => SetValue(ShowExplanationProperty, value);
    }

    public bool IsRevealed
    {
        get => GetValue(IsRevealedProperty);
        set => SetValue(IsRevealedProperty, value);
    }

    public bool ShowExtras
    {
        get => GetValue(ShowExtrasProperty);
        set => SetValue(ShowExtrasProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == TermKeyProperty)
        {
            _version++;
            _showBack = false;
            _scale.ScaleX = 1;
            Apply();
            return;
        }

        if (change.Property == CardTitleProperty || change.Property == CardCategoryProperty
            || change.Property == CardDefinitionProperty || change.Property == CardExampleProperty
            || change.Property == CardExplanationProperty             || change.Property == ShowExampleProperty
            || change.Property == ShowExplanationProperty
            || change.Property == ShowExtrasProperty)
        {
            Apply();
        }

        if (change.Property == IsRevealedProperty && change.NewValue is bool revealed && revealed != _showBack)
        {
            _ = FlipAsync(revealed);
        }
    }

    private void Apply()
    {
        CategoryText.Text = CardCategory;
        TitleText.Text = CardTitle;
        DefinitionText.Text = CardDefinition;
        ExampleText.Text = CardExample;
        ExplanationText.Text = CardExplanation;
        ExamplePanel.IsVisible = ShowExtras && ShowExample;
        ExplanationPanel.IsVisible = ShowExtras && ShowExplanation;
        FrontPanel.IsVisible = !_showBack;
        BackPanel.IsVisible = _showBack;
    }

    private async Task FlipAsync(bool toBack)
    {
        var version = ++_version;
        await AnimateAsync(1, 0);
        if (version != _version)
        {
            return;
        }

        _showBack = toBack;
        Apply();
        await AnimateAsync(0, 1);
    }

    private Task AnimateAsync(double from, double to)
    {
        var animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(170),
            Easing = new CubicEaseInOut(),
            Children =
            {
                new KeyFrame { Cue = new Cue(0), Setters = { new Setter(ScaleTransform.ScaleXProperty, from) } },
                new KeyFrame { Cue = new Cue(1), Setters = { new Setter(ScaleTransform.ScaleXProperty, to) } }
            }
        };
        return animation.RunAsync(_scale);
    }
}
