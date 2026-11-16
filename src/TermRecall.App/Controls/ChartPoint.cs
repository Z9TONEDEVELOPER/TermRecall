using System.Collections.ObjectModel;

namespace TermRecall.Controls;

public sealed class ChartPoint
{
    public ChartPoint(string label, double value)
    {
        Label = label;
        Value = value;
    }

    public string Label { get; }
    public double Value { get; }
}

public sealed class LabeledValue
{
    public LabeledValue(string label, string value, double share)
    {
        Label = label;
        Value = value;
        Share = share;
    }

    public string Label { get; }
    public string Value { get; }
    public double Share { get; }
}
