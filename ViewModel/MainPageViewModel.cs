
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pillstacular.Services;
using Pillstacular.Views;

namespace Pillstacular.ViewModel;

public partial class MainPageViewModel : ObservableObject
{
    private readonly DatabaseService _database;

    public ObservableCollection<RecentIntakeItem> RecentIntakes { get; } = new();

    [ObservableProperty]
    private bool isLoading;

    public MainPageViewModel(DatabaseService database)
    {
        _database = database;
    }

    [RelayCommand]
    private async Task LoadRecentIntakesAsync()
    {
        if (IsLoading)
            return;

        IsLoading = true;

        try
        {
            var now = DateTime.Now;
            var cutoff = now.AddHours(-24);
            var results = new List<RecentIntakeItem>();

            foreach (var medication in await _database.GetMedicationsAsync())
            {
                foreach (var entry in await _database.GetEntriesAsync(medication.Id))
                {
                    if (entry.TakenAt < cutoff || entry.TakenAt > now)
                        continue;

                    var elapsed = now - entry.TakenAt;

                    results.Add(new RecentIntakeItem
                    {
                        TakenAt = entry.TakenAt,
                        MedicationName =
                            string.IsNullOrWhiteSpace(medication.Nickname)
                                ? medication.Name
                                : medication.Nickname,
                        QuantityDisplay =
                            $"Quantity taken: {entry.QuantityTaken:g}",
                        TakenAtDisplay =
                            entry.TakenAt.ToString("MMM d, h:mm tt"),
                        ElapsedTime =
                            $"{(int)elapsed.TotalHours}h {elapsed.Minutes}m ago"
                    });
                }
            }

            RecentIntakes.Clear();

            foreach (var item in results.OrderByDescending(x => x.TakenAt))
            {
                RecentIntakes.Add(item);
            }
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Unable to Load History",
                $"Medication history could not be loaded: {ex.Message}",
                "OK");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private Task AddMedicationAsync()
    {
        return Shell.Current.GoToAsync(nameof(AddMedicationPage));
    }

    [RelayCommand]
    private Task MyMedicationsAsync()
    {
        return Shell.Current.GoToAsync("//mainTabs/medications");
    }
}
