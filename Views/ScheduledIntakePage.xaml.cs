using System.Globalization;
using Pillstacular.Services;

namespace Pillstacular.Views;

public partial class ScheduledIntakePage : ContentPage
{
    private readonly PendingScheduledDose _dose;
    private readonly ScheduledDoseService _scheduledDoses;
    private bool _processing;

    public ScheduledIntakePage(
        PendingScheduledDose dose,
        ScheduledDoseService scheduledDoses)
    {
        InitializeComponent();

        _dose = dose;
        _scheduledDoses = scheduledDoses;

        MedicationPicker.Items.Add(dose.DisplayName);
        MedicationPicker.SelectedIndex = 0;

        QuantityEntry.Text = dose.Quantity.ToString(
            "G",
            CultureInfo.CurrentCulture);

        DateTime now = DateTime.Now;

        TakenDatePicker.Date = now.Date;
        TakenTimePicker.Time = now.TimeOfDay;
    }

    private async void OnNotYetClicked(
        object? sender,
        EventArgs e)
    {
        if (_processing)
            return;

        _processing = true;
        SetButtonsEnabled(false);

        try
        {
            _scheduledDoses.MarkNotYet(_dose);
            await Navigation.PopModalAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Unable to Close Reminder",
                ex.Message,
                "OK");
        }
        finally
        {
            _processing = false;
            SetButtonsEnabled(true);
        }
    }

    private async void OnDismissClicked(
        object? sender,
        EventArgs e)
    {
        if (_processing)
            return;

        _processing = true;
        SetButtonsEnabled(false);

        try
        {
            _scheduledDoses.MarkDismissed(_dose);
            await Navigation.PopModalAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Unable to Dismiss Reminder",
                ex.Message,
                "OK");
        }
        finally
        {
            _processing = false;
            SetButtonsEnabled(true);
        }
    }

    private async void OnRecordClicked(
        object? sender,
        EventArgs e)
    {
        if (_processing)
            return;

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
            (TakenDatePicker.Date ?? DateTime.Today).Date +
            (TakenTimePicker.Time ?? DateTime.Now.TimeOfDay);

        if (takenAt > DateTime.Now)
        {
            await DisplayAlertAsync(
                "Invalid Date or Time",
                "Medication intake cannot be recorded in the future.",
                "OK");

            return;
        }

        _processing = true;
        SetButtonsEnabled(false);

        try
        {
            bool recorded =
                await _scheduledDoses.RecordIntakeAsync(
                    _dose,
                    quantity,
                    takenAt);

            if (!recorded)
            {
                await DisplayAlertAsync(
                    "Unable to Record",
                    "This scheduled reminder is no longer active. You can record the medication manually.",
                    "OK");

                return;
            }

            await Navigation.PopModalAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Unable to Record",
                ex.Message,
                "OK");
        }
        finally
        {
            _processing = false;
            SetButtonsEnabled(true);
        }
    }

    private void SetButtonsEnabled(bool enabled)
    {
        NotYetButton.IsEnabled = enabled;
        RecordButton.IsEnabled = enabled;
        DismissButton.IsEnabled = enabled;
    }
}