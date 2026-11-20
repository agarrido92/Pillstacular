
using Pillstacular.Models;
using Pillstacular.ViewModel;

namespace Pillstacular.Views;

public partial class MedicationsPage : ContentPage
{
    private readonly MedicationsViewModel _viewModel;

    public MedicationsPage(MedicationsViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = viewModel;

        _viewModel.EditMedicationRequested = EditMedicationAsync;
        _viewModel.ConfirmDeleteRequested = ConfirmDeleteAsync;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.LoadMedicationsCommand.ExecuteAsync(null);
    }

    private async Task EditMedicationAsync(Medication medication)
    {
        var parameters = new Dictionary<string, object>
        {
            ["Medication"] = medication
        };

        await Shell.Current.GoToAsync(
            nameof(AddMedicationPage),
            parameters);
    }

    private async Task<bool> ConfirmDeleteAsync(Medication medication)
    {
        return await DisplayAlert(
            "Delete Medication",
            $"Are you sure you want to delete {medication.Name}?",
            "Delete",
            "Cancel");
    }

    private async void OnAddMedicationClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(AddMedicationPage));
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
