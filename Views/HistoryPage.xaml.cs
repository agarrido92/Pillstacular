
using Pillstacular.Services;
using Pillstacular.ViewModel;

namespace Pillstacular.Views;

public partial class HistoryPage : ContentPage
{
    private readonly DatabaseService _database;

    public HistoryPage(DatabaseService database)
    {
        InitializeComponent();
        _database = database;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadHistoryAsync();
    }

    private async Task LoadHistoryAsync()
    {
        try
        {
            var now = DateTime.Now;
            var history = new List<RecentIntakeItem>();

            var medications = await _database.GetMedicationsAsync();

            foreach (var medication in medications)
            {
                var entries =
                    await _database.GetEntriesAsync(medication.Id);

                foreach (var entry in entries)
                {
                    var elapsed = now - entry.TakenAt;

                    history.Add(new RecentIntakeItem
                    {
                        MedicationName =
                            string.IsNullOrWhiteSpace(medication.Nickname)
                                ? medication.Name
                                : medication.Nickname,

                        TakenAt = entry.TakenAt,

                        QuantityDisplay =
                            $"Quantity taken: {entry.QuantityTaken:g}",

                        TakenAtDisplay =
                            entry.TakenAt.ToString("MMM d, h:mm tt"),

                        ElapsedTime =
                            elapsed.TotalMinutes >= 0
                                ? $"{(int)elapsed.TotalHours}h {elapsed.Minutes}m ago"
                                : "Future entry"
                    });
                }
            }

            HistoryList.ItemsSource = history
                .OrderByDescending(item => item.TakenAt)
                .ToList();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Unable to Load History",
                ex.Message,
                "OK");
        }
    }

    private async void OnHomeClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//mainTabs/home");
    }

    private async void OnMedicationsClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//mainTabs/medications");
    }
}
