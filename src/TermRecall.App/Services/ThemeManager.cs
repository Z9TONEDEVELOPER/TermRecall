using Avalonia;
using Avalonia.Styling;
using TermRecall.Domain.Enums;

namespace TermRecall.Services;

public static class ThemeManager
{
    public static void Apply(ThemePreference preference)
    {
        if (global::Avalonia.Application.Current is null)
        {
            return;
        }

        global::Avalonia.Application.Current.RequestedThemeVariant = preference switch
        {
            ThemePreference.Light => ThemeVariant.Light,
            ThemePreference.Dark => ThemeVariant.Dark,
            _ => ThemeVariant.Default
        };
    }
}
