
namespace Pillstacular.Views;

public partial class BottomNavigation : ContentView
{
    public static readonly BindableProperty SelectedTabProperty =
        BindableProperty.Create(
            nameof(SelectedTab),
            typeof(string),
            typeof(BottomNavigation),
            "Home",
            propertyChanged: OnSelectedTabChanged);

    public string SelectedTab
    {
        get => (string)GetValue(SelectedTabProperty);
        set => SetValue(SelectedTabProperty, value);
    }

    private bool _isNavigating;

    public BottomNavigation()
    {
        InitializeComponent();
        UpdateSelection();
    }

    private static void OnSelectedTabChanged(
        BindableObject bindable,
        object oldValue,
        object newValue)
    {
        ((BottomNavigation)bindable).UpdateSelection();
    }

    private void UpdateSelection()
    {
        if (HomeHighlight == null ||
            MedicationsHighlight == null ||
            HistoryHighlight == null)
        {
            return;
        }

        var lavender = GetColor("PillLavender");
        var purple = GetColor("PillPurple");
        var deep = GetColor("PillDeep");

        bool homeSelected = SelectedTab == "Home";
        bool medicationsSelected = SelectedTab == "Medications";
        bool historySelected = SelectedTab == "History";

        HomeHighlight.BackgroundColor =
            homeSelected ? lavender : Colors.Transparent;

        MedicationsHighlight.BackgroundColor =
            medicationsSelected ? lavender : Colors.Transparent;

        HistoryHighlight.BackgroundColor =
            historySelected ? lavender : Colors.Transparent;

        HomeLabel.TextColor =
            homeSelected ? purple : deep;

        MedicationsLabel.TextColor =
            medicationsSelected ? purple : deep;

        HistoryLabel.TextColor =
            historySelected ? purple : deep;

        HomeLabel.FontAttributes =
            homeSelected ? FontAttributes.Bold : FontAttributes.None;

        MedicationsLabel.FontAttributes =
            medicationsSelected ? FontAttributes.Bold : FontAttributes.None;

        HistoryLabel.FontAttributes =
            historySelected ? FontAttributes.Bold : FontAttributes.None;
    }

    private static Color GetColor(string key)
    {
        if (Application.Current?.Resources.TryGetValue(
                key, out var resource) == true &&
            resource is Color color)
        {
            return color;
        }

        return Colors.Transparent;
    }

    private async Task NavigateAsync(string tab)
    {
        if (_isNavigating || SelectedTab == tab)
        {
            return;
        }

        string route = tab switch
        {
            "Home" => "NavigationHome",
            "Medications" => "NavigationMedications",
            "History" => "NavigationHistory",
            _ => string.Empty
        };

        if (string.IsNullOrEmpty(route))
        {
            return;
        }

        try
        {
            _isNavigating = true;

            await Shell.Current.GoToAsync(
                route,
                animate: true);
        }
        finally
        {
            _isNavigating = false;
        }
    }

    private async void OnHomeTapped(
        object? sender,
        TappedEventArgs e)
    {
        await NavigateAsync("Home");
    }

    private async void OnMedicationsTapped(
        object? sender,
        TappedEventArgs e)
    {
        await NavigateAsync("Medications");
    }

    private async void OnHistoryTapped(
        object? sender,
        TappedEventArgs e)
    {
        await NavigateAsync("History");
    }
}
