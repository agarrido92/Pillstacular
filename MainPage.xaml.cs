
using Pillstacular.ViewModel;
using Pillstacular.Views;

namespace Pillstacular;

public partial class MainPage : ContentPage
{
    private readonly MainPageViewModel _viewModel;

    public MainPage(MainPageViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadRecentIntakesCommand.ExecuteAsync(null);
    }

    private async void OnSettingsClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(SettingsPage));
    }

    private async void OnMedicationsClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//mainTabs/medications");
    }

    private async void OnHistoryClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//mainTabs/history");
    }
}
