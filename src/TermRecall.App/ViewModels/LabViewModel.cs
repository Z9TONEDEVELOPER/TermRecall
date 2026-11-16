using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TermRecall.Domain.Algorithms;

namespace TermRecall.ViewModels;

public partial class LabViewModel : ViewModelBase
{
    public ObservableCollection<string> Steps { get; } = [];

    [ObservableProperty] private string easeText = "2,5";
    [ObservableProperty] private string intervalText = "0";
    [ObservableProperty] private string repetitionText = "0";
    [ObservableProperty] private string resultText = string.Empty;
    [ObservableProperty] private string errorText = string.Empty;
    [ObservableProperty] private bool hasError;

    public void Open()
    {
        ScreenTitle = "Лаборатория SM-2";
        Reset();
    }

    [RelayCommand]
    private void Coursework()
    {
        Reset();
        Apply("4");
        Apply("5");
        Apply("4");
        ResultText = "Контрольный пример курсовой. " + ResultText + " Ожидание: после q=4 будет EF 2,5, I=1, n=1; после q=5 — EF 2,6, I=6, n=2; после q=4 — EF 2,6, I=16, n=3. База не изменилась.";
    }

    [RelayCommand]
    private void Reset()
    {
        var start = Sm2State.Initial;
        EaseText = start.EaseFactor.ToString("0.0", CultureInfo.CurrentCulture);
        IntervalText = start.IntervalDays.ToString(CultureInfo.CurrentCulture);
        RepetitionText = start.RepetitionCount.ToString(CultureInfo.CurrentCulture);
        Steps.Clear();
        ResultText = "Начальное состояние: лёгкость 2,5, интервал 0, успешных повторений 0. Библиотека и даты повторения не изменятся.";
        ErrorText = string.Empty;
        HasError = false;
    }

    [RelayCommand]
    private void Apply(string? qualityText)
    {
        if (!int.TryParse(qualityText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var quality))
        {
            return;
        }

        if (!TryRead(out var state))
        {
            return;
        }

        Sm2Result result;
        try
        {
            result = Sm2Algorithm.Review(state, quality);
        }
        catch (ArgumentOutOfRangeException exception)
        {
            Fail(exception.Message);
            return;
        }

        EaseText = result.EaseFactor.ToString("0.###", CultureInfo.CurrentCulture);
        IntervalText = result.IntervalDays.ToString(CultureInfo.CurrentCulture);
        RepetitionText = result.RepetitionCount.ToString(CultureInfo.CurrentCulture);
        ResultText = result.Explanation;
        ErrorText = string.Empty;
        HasError = false;
        var culture = CultureInfo.CurrentCulture;
        Steps.Insert(0,
            $"q = {quality}: интервал {result.Previous.IntervalDays.ToString(culture)} → {result.IntervalDays.ToString(culture)}, лёгкость {result.Previous.EaseFactor.ToString("0.###", culture)} → {result.EaseFactor.ToString("0.###", culture)}, n = {result.RepetitionCount.ToString(culture)}");
    }

    private bool TryRead(out Sm2State state)
    {
        state = default;
        if (!TryDouble(EaseText, out var ease) || ease < Sm2Algorithm.MinimumEaseFactor)
        {
            Fail("Лёгкость — число не меньше 1,3.");
            return false;
        }

        if (!TryInt(IntervalText, out var interval) || interval < 0)
        {
            Fail("Интервал — целое число дней от 0.");
            return false;
        }

        if (!TryInt(RepetitionText, out var repetitions) || repetitions < 0)
        {
            Fail("Успешные повторения — целое число от 0.");
            return false;
        }

        state = new Sm2State(ease, interval, repetitions);
        return true;
    }

    private void Fail(string message)
    {
        ErrorText = message;
        HasError = true;
    }

    private static bool TryDouble(string text, out double value)
    {
        return double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value)
            || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private static bool TryInt(string text, out int value)
    {
        return int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value)
            || int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}
