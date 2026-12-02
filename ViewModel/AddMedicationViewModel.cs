using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Pillstacular.Models;
using Pillstacular.Services;

namespace Pillstacular.ViewModel;

public partial class AddMedicationViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;
    private readonly AndroidNotificationService _androidNotificationService;
    private Medication? _editingMedication;

    public Func<string, string, Task>? ShowAlertRequested { get; set; }
    public Func<Task>? ClosePageRequested { get; set; }

    [ObservableProperty]
    private string pageTitle = "Add Medication";

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string nickname = string.Empty;

    [ObservableProperty]
    private string strength = string.Empty;

    [ObservableProperty]
    private string unit = string.Empty;

    [ObservableProperty]
    private int formIndex = -1;

    [ObservableProperty]
    private string quantity = string.Empty;

    [ObservableProperty]
    private bool isScheduled;

    [ObservableProperty]
    private bool sunday;

    [ObservableProperty]
    private bool monday;

    [ObservableProperty]
    private bool tuesday;

    [ObservableProperty]
    private bool wednesday;

    [ObservableProperty]
    private bool thursday;

    [ObservableProperty]
    private bool friday;

    [ObservableProperty]
    private bool saturday;

    [ObservableProperty]
    private bool isSaving;

    public ObservableCollection<ReminderTimeItem> ReminderTimes
        { get; } = new();

    public AddMedicationViewModel(
        DatabaseService databaseService,
        AndroidNotificationService androidNotificationService)
    {
        _databaseService = databaseService;
        _androidNotificationService = androidNotificationService;
    }

    public async Task InitializeAsync(Medication? medication)
    {
        _editingMedication = medication;

        PageTitle = medication == null
            ? "Add Medication"
            : "Edit Medication";

        Name = medication?.Name ?? string.Empty;
        Nickname = medication?.Nickname ?? string.Empty;

        Strength = medication == null
            ? string.Empty
            : medication.Strength.ToString(CultureInfo.CurrentCulture);

        Unit = medication?.Unit ?? string.Empty;

        FormIndex = medication == null
            ? -1
            : (int)medication.Form;

        Quantity = medication == null
            ? string.Empty
            : medication.DefaultQuantity.ToString(
                CultureInfo.CurrentCulture);

        IsScheduled = medication != null && !medication.IsAsNeeded;

        Sunday = false;
        Monday = false;
        Tuesday = false;
        Wednesday = false;
        Thursday = false;
        Friday = false;
        Saturday = false;

        ReminderTimes.Clear();

        if (medication == null)
            return;

        var schedules = await _databaseService
            .GetSchedulesAsync(medication.Id);

        if (schedules.Count == 0)
            return;

        string[] days = schedules[0].DaysOfWeek
            .Split(',', StringSplitOptions.RemoveEmptyEntries);

        Sunday = days.Contains("Sunday");
        Monday = days.Contains("Monday");
        Tuesday = days.Contains("Tuesday");
        Wednesday = days.Contains("Wednesday");
        Thursday = days.Contains("Thursday");
        Friday = days.Contains("Friday");
        Saturday = days.Contains("Saturday");

        foreach (var schedule in schedules)
        {
            ReminderTimes.Add(new ReminderTimeItem
            {
                Time = schedule.ScheduledTime
            });
        }
    }

    [RelayCommand]
    private void AddReminderTime()
    {
        ReminderTimes.Add(new ReminderTimeItem());
    }

    [RelayCommand]
    private void RemoveReminderTime(ReminderTimeItem? reminder)
    {
        if (reminder != null)
            ReminderTimes.Remove(reminder);
    }

    private string GetSelectedDays()
    {
        var days = new List<string>();

        if (Sunday) days.Add("Sunday");
        if (Monday) days.Add("Monday");
        if (Tuesday) days.Add("Tuesday");
        if (Wednesday) days.Add("Wednesday");
        if (Thursday) days.Add("Thursday");
        if (Friday) days.Add("Friday");
        if (Saturday) days.Add("Saturday");

        return string.Join(",", days);
    }

    private Task ShowAlertAsync(string title, string message)
    {
        return ShowAlertRequested?.Invoke(title, message)
            ?? Task.CompletedTask;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsSaving)
            return;

        if (string.IsNullOrWhiteSpace(Name))
        {
            await ShowAlertAsync(
                "Missing Information",
                "Please enter a medication name.");
            return;
        }

        if (!double.TryParse(
            Strength,
            NumberStyles.Float,
            CultureInfo.CurrentCulture,
            out double dosage) || !double.IsFinite(dosage) || dosage <= 0)
        {
            await ShowAlertAsync(
                "Invalid Dosage",
                "Please enter a valid dosage.");
            return;
        }

        if (!double.TryParse(
            Quantity,
            NumberStyles.Float,
            CultureInfo.CurrentCulture,
            out double count) || !double.IsFinite(count) || count <= 0)
        {
            await ShowAlertAsync(
                "Invalid Quantity",
                "Please enter a valid quantity.");
            return;
        }

        string[] validUnits =
        {
            "mg", "mcg", "g", "mL", "units", "Other"
        };

        if (!validUnits.Contains(Unit) ||
            FormIndex < 0 ||
            FormIndex > (int)MedicationForm.Other)
        {
            await ShowAlertAsync(
                "Missing Information",
                "Please select a unit and medication form.");
            return;
        }

        string selectedDays = string.Empty;

        if (IsScheduled)
        {
            selectedDays = GetSelectedDays();

            if (string.IsNullOrEmpty(selectedDays))
            {
                await ShowAlertAsync(
                    "Missing Schedule",
                    "Please select at least one reminder day.");
                return;
            }

            if (ReminderTimes.Count == 0)
            {
                await ShowAlertAsync(
                    "Missing Schedule",
                    "Please add at least one reminder time.");
                return;
            }
        }

        IsSaving = true;

        try
        {
            var medication = _editingMedication ?? new Medication();

            medication.Name = Name.Trim();
            medication.Nickname = Nickname.Trim();
            medication.Strength = dosage;
            medication.Unit = Unit;
            medication.Form = (MedicationForm)FormIndex;
            medication.DefaultQuantity = count;
            medication.IsAsNeeded = !IsScheduled;

            await _databaseService.SaveMedicationAsync(medication);

            await _databaseService.DeleteSchedulesAsync(medication.Id);

            if (IsScheduled)
            {
                foreach (var time in ReminderTimes
                    .Select(item => item.Time)
                    .Distinct())
                {
                    var schedule = new MedicationSchedule
                    {
                        MedicationId = medication.Id,
                        ScheduledTime = time,
                        Quantity = count,
                        DaysOfWeek = selectedDays
                    };

                    await _databaseService.SaveScheduleAsync(schedule);
                }
            }

#if ANDROID
            await _androidNotificationService.RestartAsync();
#endif

            await ShowAlertAsync(
                "Success",
                _editingMedication == null
                    ? "Medication saved successfully."
                    : "Medication updated successfully.");

            if (ClosePageRequested != null)
                await ClosePageRequested();
        }
        catch (Exception ex)
        {
            await ShowAlertAsync(
                "Unable to Save Medication",
                ex.Message);
        }
        finally
        {
            IsSaving = false;
        }
    }
}