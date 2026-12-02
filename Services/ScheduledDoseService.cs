using Pillstacular.Models;

namespace Pillstacular.Services;

public class ScheduledDoseService
{
    private readonly DatabaseService _database;

    private static readonly TimeSpan ConfirmationWindow =
        TimeSpan.FromHours(4);

    public ScheduledDoseService(DatabaseService database)
    {
        _database = database;
    }

    public async Task<List<PendingScheduledDose>>
        GetPendingDosesAsync(DateTime? referenceTime = null)
    {
        DateTime now = referenceTime ?? DateTime.Now;
        DateTime earliest = now - ConfirmationWindow;

        var pending = new List<PendingScheduledDose>();

        var medications = await _database.GetMedicationsAsync();

        foreach (var medication in medications)
        {
            if (!medication.IsActive || medication.IsAsNeeded)
                continue;

            var schedules = await _database
                .GetSchedulesAsync(medication.Id);

            var entries = await _database
                .GetEntriesAsync(medication.Id);

            foreach (var schedule in schedules)
            {
                for (DateTime date = earliest.Date;
                     date <= now.Date;
                     date = date.AddDays(1))
                {
                    if (!IsScheduledForDay(schedule, date.DayOfWeek))
                        continue;

                    DateTime scheduledAt =
                        date.Add(schedule.ScheduledTime);

                    if (scheduledAt > now ||
                        now - scheduledAt >= ConfirmationWindow)
                        continue;

                    bool alreadyTaken = entries.Any(entry =>
                        entry.TakenAt >= scheduledAt &&
                        entry.TakenAt < scheduledAt + ConfirmationWindow);

                    if (alreadyTaken)
                        continue;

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
                        ExpiresAt = scheduledAt + ConfirmationWindow
                    });
                }
            }
        }

        return pending
            .OrderBy(dose => dose.ScheduledAt)
            .ThenBy(dose => dose.MedicationName)
            .ToList();
    }

    public async Task<bool> ConfirmTakenAsync(
        PendingScheduledDose dose,
        DateTime? referenceTime = null)
    {
        DateTime now = referenceTime ?? DateTime.Now;

        if (now < dose.ScheduledAt ||
            now >= dose.ExpiresAt)
        {
            return false;
        }

        var pending = await GetPendingDosesAsync(now);

        bool isPending = pending.Any(item =>
            item.MedicationId == dose.MedicationId &&
            item.ScheduleId == dose.ScheduleId &&
            item.ScheduledAt == dose.ScheduledAt);

        if (!isPending)
            return false;

        await _database.SaveEntryAsync(new MedicationEntry
        {
            MedicationId = dose.MedicationId,
            QuantityTaken = dose.Quantity,
            TakenAt = now
        });

        return true;
    }

    private static bool IsScheduledForDay(
        MedicationSchedule schedule,
        DayOfWeek day)
    {
        var days = schedule.DaysOfWeek.Split(
            ',',
            StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries);

        return days.Contains(
            day.ToString(),
            StringComparer.OrdinalIgnoreCase);
    }
}

public class PendingScheduledDose
{
    public int MedicationId { get; set; }

    public int ScheduleId { get; set; }

    public string MedicationName { get; set; } =
        string.Empty;

    public string Nickname { get; set; } =
        string.Empty;

    public double Strength { get; set; }

    public string Unit { get; set; } =
        string.Empty;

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
