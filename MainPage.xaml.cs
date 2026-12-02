
using Pillstacular.Models;
using Pillstacular.Services;
using Pillstacular.ViewModel;
using Pillstacular.Views;
using System.Globalization;

namespace Pillstacular;

public partial class MainPage : ContentPage
{
    private readonly MainPageViewModel _viewModel;
    private readonly DatabaseService _database;
    private readonly ScheduledDoseService _scheduledDoseService;

    private readonly List<Medication> _availableMedications = new();

    private bool _savingIntake;
    private bool _checkingScheduledDoses;

    public MainPage(
        MainPageViewModel viewModel,
        DatabaseService database,
        ScheduledDoseService scheduledDoseService)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _database = database;
        _scheduledDoseService = scheduledDoseService;

        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.LoadRecentIntakesCommand.ExecuteAsync(null);
        await CheckScheduledDosesAsync();
    }

    private async Task CheckScheduledDosesAsync()
    {
        if (_checkingScheduledDoses)
            return;

        _checkingScheduledDoses = true;

        try
        {
            var pendingDoses =
                await _scheduledDoseService.GetPendingDosesAsync();

            foreach (var dose in pendingDoses)
            {
                if (DateTime.Now >= dose.ExpiresAt)
                    continue;

                string medicationName = dose.DisplayName;

                string message =
                    $"{medicationName}\n\n" +
                    $"Scheduled time: {dose.ScheduledTimeDisplay}\n" +
                    $"{dose.QuantityDisplay}\n\n" +
                    "Have you taken this medication?";

                bool confirmed = await DisplayAlertAsync(
                    "Scheduled Medication",
                    message,
                    "Yes, Taken",
                    "Not Yet");

                if (!confirmed)
                    continue;

                bool saved =
                    await _scheduledDoseService.ConfirmTakenAsync(dose);

                if (!saved)
                {
                    await DisplayAlertAsync(
                        "Confirmation Unavailable",
                        "This scheduled dose is no longer available for confirmation.",
                        "OK");

                    continue;
                }

                await _viewModel.LoadRecentIntakesCommand
                    .ExecuteAsync(null);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Unable to Check Scheduled Medications",
                ex.Message,
                "OK");
        }
        finally
        {
            _checkingScheduledDoses = false;
        }
    }

    private async void OnRecordIntakeClicked(
        object? sender,
        EventArgs e)
    {
        try
        {
            var medications = await _database.GetMedicationsAsync();

            _availableMedications.Clear();
            _availableMedications.AddRange(
                medications
                    .Where(m => m.IsActive)
                    .OrderBy(m => m.Name));

            if (_availableMedications.Count == 0)
            {
                await DisplayAlertAsync(
                    "No Active Medications",
                    "Add a medication before recording an intake.",
                    "OK");

                return;
            }

            MedicationPicker.Items.Clear();

            foreach (var medication in _availableMedications)
            {
                string displayName =
                    string.IsNullOrWhiteSpace(medication.Nickname)
                        ? medication.Name
                        : $"{medication.Name} ({medication.Nickname})";

                MedicationPicker.Items.Add(displayName);
            }

            var now = DateTime.Now;

            IntakeDatePicker.Date = now.Date;
            IntakeTimePicker.Time = now.TimeOfDay;

            MedicationPicker.SelectedIndex = 0;

            IntakeOverlay.Opacity = 0;
            IntakeOverlay.IsVisible = true;

            await IntakeOverlay.FadeToAsync(
                1, 180, Easing.CubicOut);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Unable to Open Intake Form",
                ex.Message,
                "OK");
        }
    }

    private void OnMedicationSelected(
        object? sender,
        EventArgs e)
    {
        int index = MedicationPicker.SelectedIndex;

        if (index < 0 || index >= _availableMedications.Count)
            return;

        var medication = _availableMedications[index];

        QuantityEntry.Text =
            medication.DefaultQuantity.ToString(
                "G",
                CultureInfo.CurrentCulture);
    }

    private async void OnCancelIntakeClicked(
        object? sender,
        EventArgs e)
    {
        if (_savingIntake)
            return;

        await CloseIntakeFormAsync();
    }

    private async Task CloseIntakeFormAsync()
    {
        await IntakeOverlay.FadeToAsync(
            0, 180, Easing.CubicIn);

        IntakeOverlay.IsVisible = false;
    }

    private async void OnSaveIntakeClicked(
        object? sender,
        EventArgs e)
    {
        if (_savingIntake)
            return;

        int index = MedicationPicker.SelectedIndex;

        if (index < 0 || index >= _availableMedications.Count)
        {
            await DisplayAlertAsync(
                "Medication Required",
                "Select a medication.",
                "OK");

            return;
        }

        if (!double.TryParse(
                QuantityEntry.Text,
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out double quantity) ||
            !double.IsFinite(quantity) ||
            quantity <= 0)
        {
            await DisplayAlertAsync(
                "Invalid Quantity",
                "Enter a quantity greater than zero.",
                "OK");

            return;
        }

        DateTime takenAt =
            (IntakeDatePicker.Date ?? DateTime.Today).Date +
            (IntakeTimePicker.Time ?? DateTime.Now.TimeOfDay);

        if (takenAt > DateTime.Now)
        {
            await DisplayAlertAsync(
                "Invalid Date or Time",
                "Medication intake cannot be recorded in the future.",
                "OK");

            return;
        }

        _savingIntake = true;
        SaveIntakeButton.IsEnabled = false;

        try
        {
            var medication = _availableMedications[index];

            var entry = new MedicationEntry
            {
                MedicationId = medication.Id,
                QuantityTaken = quantity,
                TakenAt = takenAt
            };

            await _database.SaveEntryAsync(entry);

            await CloseIntakeFormAsync();

            await _viewModel.LoadRecentIntakesCommand
                .ExecuteAsync(null);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Unable to Save Intake",
                ex.Message,
                "OK");
        }
        finally
        {
            _savingIntake = false;
            SaveIntakeButton.IsEnabled = true;
        }
    }

    private async void OnSettingsClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(SettingsPage));
    }

    private async void OnMedicationsClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync("//mainTabs/medications");
    }

    private async void OnHistoryClicked(
        object? sender,
        EventArgs e)
    {
        await Shell.Current.GoToAsync("//mainTabs/history");
    }
}
