using Avalonia.Controls;
using Avalonia.Controls.Templates;
using TermRecall.ViewModels;
using TermRecall.Views;

namespace TermRecall;

public class ViewLocator : IDataTemplate
{
    private static readonly Dictionary<Type, Func<Control>> Map = new()
    {
        [typeof(DashboardViewModel)] = () => new DashboardView(),
        [typeof(StudyViewModel)] = () => new StudyView(),
        [typeof(ReviewSessionViewModel)] = () => new ReviewView(),
        [typeof(WrittenRecallViewModel)] = () => new WrittenRecallView(),
        [typeof(AssessmentViewModel)] = () => new AssessmentView(),
        [typeof(LabViewModel)] = () => new LabView(),
        [typeof(CardDraftViewModel)] = () => new CardDraftView(),
        [typeof(LibraryViewModel)] = () => new LibraryView(),
        [typeof(TermEditViewModel)] = () => new TermEditView(),
        [typeof(DeckEditViewModel)] = () => new DeckEditView(),
        [typeof(TermDetailsViewModel)] = () => new TermDetailsView(),
        [typeof(StatisticsViewModel)] = () => new StatisticsView(),
        [typeof(HistoryViewModel)] = () => new HistoryView(),
        [typeof(SettingsViewModel)] = () => new SettingsView()
    };

    public Control Build(object? param)
    {
        if (param is not null && Map.TryGetValue(param.GetType(), out var factory))
        {
            return factory();
        }

        return new TextBlock { Text = "Экран не найден" };
    }

    public bool Match(object? data) => data is ViewModelBase;
}
