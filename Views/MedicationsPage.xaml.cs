
using Pillstacular.Models;
using Pillstacular.ViewModel;

namespace Pillstacular.Views;

public partial class MedicationsPage : ContentPage
{
    private readonly MedicationsViewModel _viewModel;

    private bool _showingActive = true;
    private bool _tabIsAnimating;
    private const uint TabAnimationDuration = 260;

    public MedicationsPage(MedicationsViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = viewModel;

        _viewModel.EditMedicationRequested = EditMedicationAsync;
        _viewModel.ConfirmDeleteRequested = ConfirmDeleteAsync;
        _viewModel.ConfirmReactivateRequested = ConfirmReactivateAsync;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.LoadMedicationsCommand.ExecuteAsync(null);
    }

    private void OnMedicationTabTrackSizeChanged(
        object? sender,
        EventArgs e)
    {
        var tabWidth = (MedicationTabTrack.Width - 8) / 2;

        if (tabWidth <= 0)
            return;

        TabIndicator.WidthRequest = tabWidth;

        if (!_tabIsAnimating)
        {
            TabIndicator.TranslationX =
                _showingActive ? 0 : tabWidth;
        }
    }

    private async void OnActiveTabClicked(
        object? sender,
        EventArgs e)
    {
        await SetMedicationTabAsync(true);
    }

    private async void OnInactiveTabClicked(
        object? sender,
        EventArgs e)
    {
        await SetMedicationTabAsync(false);
    }

    private async Task SetMedicationTabAsync(bool active)
    {
        if (_showingActive == active || _tabIsAnimating)
            return;

        _tabIsAnimating = true;

        var outgoing = active
            ? InactiveMedicationsList
            : ActiveMedicationsList;

        var incoming = active
            ? ActiveMedicationsList
            : InactiveMedicationsList;

        var direction = active ? 1 : -1;

        var distance = Math.Max(
            1,
            MedicationTabTrack.Width);

        var tabWidth =
            (MedicationTabTrack.Width - 8) / 2;

        try
        {
            // Prepare incoming content offscreen.
            incoming.TranslationX = -direction * distance;
            incoming.Opacity = 0;
            incoming.IsVisible = true;

            if (active)
            {
                AddMedicationButton.Opacity = 0;
                AddMedicationButton.IsVisible = true;
            }

            // All animations run together.
            var animations = new List<Task>
            {
                outgoing.TranslateTo(
                    direction * distance,
                    0,
                    TabAnimationDuration,
                    Easing.CubicInOut),

                outgoing.FadeTo(
                    0,
                    TabAnimationDuration,
                    Easing.CubicInOut),

                incoming.TranslateTo(
                    0,
                    0,
                    TabAnimationDuration,
                    Easing.CubicInOut),

                incoming.FadeTo(
                    1,
                    TabAnimationDuration,
                    Easing.CubicInOut),

                AddMedicationButton.FadeTo(
                    active ? 1 : 0,
                    TabAnimationDuration,
                    Easing.CubicInOut)
            };

            if (tabWidth > 0)
            {
                animations.Add(
                    TabIndicator.TranslateTo(
                        active ? 0 : tabWidth,
                        0,
                        TabAnimationDuration,
                        Easing.CubicInOut));
            }

            await Task.WhenAll(animations);

            _showingActive = active;

            var deep = (Color)Application.Current!
                .Resources["PillDeep"];

            ActiveTabButton.TextColor = active
                ? Colors.White
                : deep;

            InactiveTabButton.TextColor = active
                ? deep
                : Colors.White;

            ActiveTabButton.FontAttributes = active
                ? FontAttributes.Bold
                : FontAttributes.None;

            InactiveTabButton.FontAttributes = active
                ? FontAttributes.None
                : FontAttributes.Bold;
        }
        finally
        {
            outgoing.IsVisible = false;
            outgoing.TranslationX = 0;
            outgoing.Opacity = 1;

            incoming.TranslationX = 0;
            incoming.Opacity = 1;

            AddMedicationButton.IsVisible = active;
            AddMedicationButton.Opacity = 1;

            _tabIsAnimating = false;
        }
    }

    private async Task EditMedicationAsync(
        Medication medication)
    {
        var parameters = new Dictionary<string, object>
        {
            ["Medication"] = medication
        };

        await Shell.Current.GoToAsync(
            nameof(AddMedicationPage),
            parameters);
    }

    private async Task<bool> ConfirmDeleteAsync(
        Medication medication)
    {
        return await DisplayAlert(
            "Delete Medication",
            $"Are you sure you want to delete {medication.Name}?",
            "Delete",
            "Cancel");
    }

    private async Task<bool> ConfirmReactivateAsync(
        Medication medication)
    {
        return await DisplayAlert(
            "Reactivate Medication",
            $"Reactivate {medication.Name}? Previous reminders will not be restored.",
            "Reactivate",
            "Cancel");
    }

    private async void OnAddMedicationClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync(
            nameof(AddMedicationPage));
    }

    private async void OnHomeClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync("//mainTabs/home");
    }

    private async void OnHistoryClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync("//mainTabs/history");
    }
}
