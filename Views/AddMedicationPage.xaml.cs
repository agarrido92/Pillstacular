
using Pillstacular.Models;
using Pillstacular.ViewModel;

namespace Pillstacular.Views;

public partial class AddMedicationPage : ContentPage, IQueryAttributable
{
    private readonly AddMedicationViewModel _viewModel;
    private Medication? _medication;
    private bool _initialized;

    public AddMedicationPage(AddMedicationViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = viewModel;

        _viewModel.ShowAlertRequested = ShowAlertAsync;
        _viewModel.ClosePageRequested = ClosePageAsync;
    }

    public void ApplyQueryAttributes(
        IDictionary<string, object> query)
    {
        if (query.TryGetValue("Medication", out var value)
            && value is Medication medication)
        {
            _medication = medication;
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_initialized)
            return;

        _initialized = true;
        await _viewModel.InitializeAsync(_medication);
    }

    private async Task ShowAlertAsync(
        string title,
        string message)
    {
        await DisplayAlert(title, message, "OK");
    }

    private async Task ClosePageAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    private async void OnCancelClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
