using Avalonia.Controls.ApplicationLifetimes;
using Microsoft.Extensions.DependencyInjection;
using TermRecall.Application.Abstractions;
using TermRecall.Application.Services;
using TermRecall.Infrastructure;
using TermRecall.Infrastructure.Seeding;
using TermRecall.Navigation;
using TermRecall.Services;
using TermRecall.ViewModels;

namespace TermRecall.Hosting;

public static class AppHost
{
    public static Action<IServiceCollection>? ConfigurePlatform { get; set; }
    public static IServiceProvider Services { get; private set; } = null!;
    private static bool _started;

    public static void Start()
    {
        if (_started)
        {
            return;
        }

        var profile = DataProfiles.ResolveStartupProfile();
        var demo = profile == DataProfiles.DemoName;

        if (demo)
        {
            DemoDatabaseBuilder.EnsureAsync(DataProfiles.DemoDatabasePath, DateTime.UtcNow, CancellationToken.None)
                .GetAwaiter().GetResult();
        }

        var seedStarter = !demo;
#if !DEBUG
        seedStarter = false;
#endif

        var services = new ServiceCollection();
        services.AddTermRecall(demo ? DataProfiles.DemoDatabasePath : DataProfiles.UserDatabasePath, seedStarter);
        services.AddSingleton<StudySessionState>();
        services.AddSingleton<AppNavigator>();
        services.AddSingleton<IAppNavigator>(provider => provider.GetRequiredService<AppNavigator>());
        services.AddSingleton<IDocumentPicker, AvaloniaDocumentPicker>();
        services.AddSingleton<IAudioPlayback, SystemAudioPlayback>();
        services.AddSingleton<ShellViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<StudyViewModel>();
        services.AddTransient<ReviewSessionViewModel>();
        services.AddTransient<WrittenRecallViewModel>();
        services.AddTransient<AssessmentViewModel>();
        services.AddTransient<LabViewModel>();
        services.AddTransient<CardDraftViewModel>();
        services.AddTransient<LibraryViewModel>();
        services.AddTransient<TermEditViewModel>();
        services.AddTransient<DeckEditViewModel>();
        services.AddTransient<TermDetailsViewModel>();
        services.AddTransient<StatisticsViewModel>();
        services.AddTransient<HistoryViewModel>();
        services.AddTransient<SettingsViewModel>();
        ConfigurePlatform?.Invoke(services);

        Services = services.BuildServiceProvider();
        _started = true;

        _ = InitializeAsync();
    }

    private static async Task InitializeAsync()
    {
        try
        {
            await Services.GetRequiredService<IDatabaseInitializer>().InitializeAsync(CancellationToken.None);
            var settings = await Services.GetRequiredService<ISettingsService>().GetAsync(CancellationToken.None);
            ThemeManager.Apply(settings.Theme);
            await Services.GetRequiredService<IReminderScheduler>().ApplyAsync(settings, CancellationToken.None);
        }
        catch (Exception)
        {
            // Startup should not block the UI thread; non-critical services can retry later.
        }
    }

    public static void Release()
    {
        if (Services is IAsyncDisposable disposable)
        {
            disposable.DisposeAsync().AsTask().GetAwaiter().GetResult();
        }

        Services = null!;
        _started = false;
    }

    public static void BindShell()
    {
        var shell = Services.GetRequiredService<ShellViewModel>();
        if (global::Avalonia.Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop && desktop.MainWindow is not null)
        {
            desktop.MainWindow.DataContext = shell;
        }
        else if (global::Avalonia.Application.Current?.ApplicationLifetime is ISingleViewApplicationLifetime single && single.MainView is not null)
        {
            single.MainView.DataContext = shell;
        }
    }
}
