using System.Globalization;
using TermRecall.Domain.Algorithms;
using TermRecall.Domain.Enums;

namespace TermRecall.Services;

public static class TextFormat
{
    private static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    public static string Percent(double value) => value.ToString("0.#", Ru) + "%";

    public static string Decimal(double value) => value.ToString("0.##", Ru);

    public static string Status(TermStatus status) => status switch
    {
        TermStatus.New => "Новый",
        TermStatus.Learning => "Изучается",
        TermStatus.Review => "Повторяется",
        TermStatus.Mastered => "Освоен",
        TermStatus.Difficult => "Сложный",
        _ => status.ToString()
    };

    public static string When(DateTime? utc, TimeZoneInfo zone)
    {
        if (utc is null)
        {
            return "не назначено";
        }

        var local = TimeZoneInfo.ConvertTimeFromUtc(ReviewCalendar.EnsureUtc(utc.Value), zone);
        return local.ToString("dd.MM.yyyy HH:mm", Ru);
    }

    public static string Day(DateOnly date) => date.ToString("dd.MM", Ru);

    public static string LongDate(DateTime utcNow, TimeZoneInfo zone)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(ReviewCalendar.EnsureUtc(utcNow), zone);
        return local.ToString("d MMMM", Ru);
    }

    public static string Duration(TimeSpan span)
    {
        if (span < TimeSpan.Zero)
        {
            span = TimeSpan.Zero;
        }

        if (span.TotalHours >= 1)
        {
            return $"{(int)span.TotalHours} ч {span.Minutes:00} мин";
        }

        if (span.TotalMinutes >= 1)
        {
            return $"{(int)span.TotalMinutes} мин {span.Seconds:00} с";
        }

        return $"{(int)span.TotalSeconds} с";
    }

    public static string Greeting(DateTime utcNow, TimeZoneInfo zone, string name)
    {
        var hour = TimeZoneInfo.ConvertTimeFromUtc(ReviewCalendar.EnsureUtc(utcNow), zone).Hour;
        var hello = hour switch
        {
            >= 5 and < 12 => "Доброе утро",
            >= 12 and < 18 => "Добрый день",
            >= 18 and < 23 => "Добрый вечер",
            _ => "Доброй ночи"
        };
        return string.IsNullOrWhiteSpace(name) ? hello : $"{hello}, {name.Trim()}";
    }
}

public sealed class StudySessionState
{
    public List<Guid> Remaining { get; } = [];
    public StudyMode Mode { get; set; }
    public Guid? DeckId { get; set; }
    public bool IgnoreLimit { get; set; }
    public int Reviewed { get; set; }
    public int Successful { get; set; }
    public int Mastered { get; set; }
    public int IntervalChanges { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public List<int> Qualities { get; } = [];
    public List<Guid> Failed { get; } = [];
    public bool HasSession => Remaining.Count > 0;

    public void Clear()
    {
        Remaining.Clear();
        Reviewed = 0;
        Successful = 0;
        Mastered = 0;
        IntervalChanges = 0;
        StartedAtUtc = default;
        Qualities.Clear();
        Failed.Clear();
    }
}
