
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pillstacular.Models;
using Pillstacular.Services;

namespace Pillstacular.ViewModel;

public partial class MedicationsViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;

    public ObservableCollection<Medication> Medications { get; } = new();

    public Func<Medication, Task>? EditMedicationRequested { get; set; }

    public Func<Medication, Task<bool>>? ConfirmDeleteRequested { get; set; }

    [ObservableProperty]
    private bool isLoading;

    public MedicationsViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    [RelayCommand]
    private async Task LoadMedicationsAsync()
    {
        if (IsLoading)
            return;

        IsLoading = true;

        try
        {
            var medications = await _databaseService.GetMedicationsAsync();

            Medications.Clear();

            foreach (var medication in medications.Where(m => m.IsActive))
            {
                Medications.Add(medication);
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task EditMedicationAsync(Medication? medication)
    {
        if (medication == null || EditMedicationRequested == null)
            return;

        await EditMedicationRequested(medication);
    }

    [RelayCommand]
    private async Task DeleteMedicationAsync(Medication? medication)
    {
        if (medication == null || ConfirmDeleteRequested == null)
            return;

        bool confirmed = await ConfirmDeleteRequested(medication);

        if (!confirmed)
            return;

        await _databaseService.DeleteMedicationAsync(medication);

        Medications.Remove(medication);
    }
}
