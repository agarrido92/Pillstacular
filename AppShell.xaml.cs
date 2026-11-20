
using Pillstacular.Views;

namespace Pillstacular;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute(
            nameof(AddMedicationPage),
            typeof(AddMedicationPage));

        Routing.RegisterRoute(
            nameof(SettingsPage),
            typeof(SettingsPage));

        Routing.RegisterRoute(
            "NavigationHome",
            typeof(MainPage));

        Routing.RegisterRoute(
            "NavigationMedications",
            typeof(MedicationsPage));

        Routing.RegisterRoute(
            "NavigationHistory",
            typeof(HistoryPage));
    }
}
