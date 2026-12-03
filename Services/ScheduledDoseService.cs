
using Pillstacular.Models;

namespace Pillstacular.Services;

public sealed class ScheduledDoseService
{
    private readonly DatabaseService _database;
    private readonly ScheduledReminderStateService _reminderState;

    private static readonly TimeSpan ConfirmationWindow =
        TimeSpan.FromHours(4);

    public ScheduledDoseService(
        DatabaseService database,
        ScheduledReminderStateService reminderState)
    {
        _database = database;
        _reminderState = reminderState;
    }

    public async Task<List<PendingScheduledDose>> GetPendingDosesAsync(
        DateTime? referenceTime = null)
    {
        DateTime now = referenceTime ?? DateTime.Now;
        var pending = new List<PendingScheduledDose>();

        var medications = await _database.GetMedicationsAsync();

        foreach (var medication in medications)
        {
            if (!medication.IsActive || medication.IsAsNeeded)
                continue;

            var schedules = await _database.GetSchedulesAsync(
                medication.Id);

            foreach (var schedule in schedules)
            {
                for (int dayOffset = -1; dayOffset <= 0; dayOffset++)
                {
                    DateTime scheduledDate =
                        now.Date.AddDays(dayOffset);

                    if (!IsScheduledForDay(
                            schedule,
                            scheduledDate.DayOfWeek))
                    {
                        continue;
                    }

                    DateTime scheduledAt =
                        scheduledDate + schedule.ScheduledTime;

                    if (now < scheduledAt ||
                        now >= scheduledAt.Add(ConfirmationWindow))
                    {
                        continue;
                    }

                    if (!_reminderState.CanOpenScheduledIntake(
                            schedule.Id,
                            scheduledAt,
                            now))
                    {
                        continue;
                    }

                    pending.Add(new PendingScheduledDose
                    {
                        MedicationId = medication.Id,
                        ScheduleId = schedule.Id,
                        MedicationName = medication.Name,
                        Nickname = medication.Nickname,
                        Strength = medication.Strength,
                        Unit = medication.Unit,
                        Quantity = schedule.Quantity,
                        ScheduledAt = scheduledAt,
                        ExpiresAt = scheduledAt.Add(ConfirmationWindow)
                    });
                }
            }
        }

        return pending
            .OrderBy(dose => dose.ScheduledAt)
            .ToList();
    }

    public bool ShouldPromptInApp(
        PendingScheduledDose dose,
        DateTime? referenceTime = null)
    {
        return _reminderState.ShouldPromptInApp(
            dose.ScheduleId,
            dose.ScheduledAt,
            referenceTime);
    }

    public void MarkPromptShown(PendingScheduledDose dose)
    {
        _reminderState.MarkPromptShown(
            dose.ScheduleId,
            dose.ScheduledAt);
    }

    public void MarkNotYet(PendingScheduledDose dose)
    {
        _reminderState.MarkNotYet(
            dose.ScheduleId,
            dose.ScheduledAt);
    }

    public void MarkDismissed(PendingScheduledDose dose)
    {
        _reminderState.MarkDismissed(
            dose.ScheduleId,
            dose.ScheduledAt);
    }

    public void OnAppPaused()
    {
        _reminderState.OnAppPaused();
    }

    public void OnAppResumed()
    {
        _reminderState.OnAppResumed();
    }

    public bool CanOpenScheduledIntake(
        PendingScheduledDose dose,
        DateTime? referenceTime = null)
    {
        return _reminderState.CanOpenScheduledIntake(
            dose.ScheduleId,
            dose.ScheduledAt,
            referenceTime);
    }

    public async Task<bool> ConfirmTakenAsync(
        PendingScheduledDose dose,
        DateTime? referenceTime = null)
    {
        DateTime now = referenceTime ?? DateTime.Now;

        if (!CanOpenScheduledIntake(dose, now))
            return false;

        var entry = new MedicationEntry
        {
            MedicationId = dose.MedicationId,
            QuantityTaken = dose.Quantity,
            TakenAt = now
        };

        await _database.SaveEntryAsync(entry);

        _reminderState.MarkRecorded(
            dose.ScheduleId,
            dose.ScheduledAt);

        return true;
    }

    public async Task<bool> RecordIntakeAsync(
        PendingScheduledDose dose,
        double quantity,
        DateTime takenAt,
        DateTime? referenceTime = null)
    {
        DateTime now = referenceTime ?? DateTime.Now;

        if (!CanOpenScheduledIntake(dose, now))
            return false;

        if (!double.IsFinite(quantity) ||
            quantity <= 0 ||
            takenAt > now)
        {
            return false;
        }

        var entry = new MedicationEntry
        {
            MedicationId = dose.MedicationId,
            QuantityTaken = quantity,
            TakenAt = takenAt
        };

        await _database.SaveEntryAsync(entry);

        _reminderState.MarkRecorded(
            dose.ScheduleId,
            dose.ScheduledAt);

        return true;
    }

    private static bool IsScheduledForDay(
        MedicationSchedule schedule,
        DayOfWeek day)
    {
        if (string.IsNullOrWhiteSpace(schedule.DaysOfWeek))
            return false;

        var days = schedule.DaysOfWeek.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries);

        return days.Contains(
            day.ToString(),
            StringComparer.OrdinalIgnoreCase);
    }
}

public sealed class PendingScheduledDose
{
    public int MedicationId { get; set; }

    public int ScheduleId { get; set; }

    public string MedicationName { get; set; } = string.Empty;

    public string Nickname { get; set; } = string.Empty;

    public double Strength { get; set; }

    public string Unit { get; set; } = string.Empty;

    public double Quantity { get; set; }

    public DateTime ScheduledAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public string DisplayName =>
        string.IsNullOrWhiteSpace(Nickname)
            ? MedicationName
            : Nickname;

    public string DosageDisplay =>
        $"{Strength:G} {Unit}".Trim();

    public string QuantityDisplay =>
        $"Quantity: {Quantity:G}";

    public string ScheduledTimeDisplay =>
        ScheduledAt.ToString("h:mm tt");
}
